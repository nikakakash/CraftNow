/**
 * Minimal Chrome DevTools Protocol client — zero dependencies.
 *
 * Why hand-rolled: the overflow sweep needs real layout numbers
 * (document.scrollWidth vs clientWidth), which only a real browser can give.
 * Playwright/Puppeteer would each pull ~300MB of browser download into a
 * zero-budget project that already has Chrome installed, and `ws` would mean a
 * package.json in tests/. This is ~150 lines and needs neither.
 *
 * Implements only what the sweep uses: RFC 6455 client frames (masked, with
 * extended lengths), and the handful of CDP domains below.
 */

import net from 'node:net';
import crypto from 'node:crypto';
import { spawn } from 'node:child_process';
import os from 'node:os';
import path from 'node:path';
import fs from 'node:fs';

// ── WebSocket (client side of RFC 6455, only what CDP needs) ──────────────

class MiniSocket {
  constructor(socket) {
    this.socket = socket;
    this.buffer = Buffer.alloc(0);
    this.onmessage = () => {};
    socket.on('data', (chunk) => {
      this.buffer = Buffer.concat([this.buffer, chunk]);
      this.drain();
    });
  }

  /**
   * Parse as many whole frames as the buffer currently holds. CDP replies
   * routinely span multiple TCP reads, so a partial frame must be left in the
   * buffer rather than thrown away.
   */
  drain() {
    for (;;) {
      if (this.buffer.length < 2) return;
      const b1 = this.buffer[1];
      let len = b1 & 0x7f;
      let offset = 2;

      if (len === 126) {
        if (this.buffer.length < 4) return;
        len = this.buffer.readUInt16BE(2);
        offset = 4;
      } else if (len === 127) {
        if (this.buffer.length < 10) return;
        // Frames >4GB are not a thing here; the high word is always zero.
        len = Number(this.buffer.readBigUInt64BE(2));
        offset = 10;
      }

      // Server-to-client frames are never masked, so there is no mask key.
      if (this.buffer.length < offset + len) return;

      const opcode = this.buffer[0] & 0x0f;
      const payload = this.buffer.subarray(offset, offset + len);
      this.buffer = this.buffer.subarray(offset + len);

      // 0x1 text, 0x0 continuation. CDP never fragments in practice; ignore
      // control frames (ping/pong/close) rather than feeding them to JSON.parse.
      if (opcode === 0x1 || opcode === 0x0) this.onmessage(payload.toString('utf8'));
    }
  }

  send(text) {
    const payload = Buffer.from(text, 'utf8');
    const len = payload.length;
    let header;

    if (len < 126) {
      header = Buffer.alloc(2);
      header[1] = 0x80 | len;
    } else if (len < 65536) {
      header = Buffer.alloc(4);
      header[1] = 0x80 | 126;
      header.writeUInt16BE(len, 2);
    } else {
      header = Buffer.alloc(10);
      header[1] = 0x80 | 127;
      header.writeBigUInt64BE(BigInt(len), 2);
    }
    header[0] = 0x81; // FIN + text frame

    // Client frames MUST be masked or the server closes the connection.
    const mask = crypto.randomBytes(4);
    const masked = Buffer.alloc(len);
    for (let i = 0; i < len; i++) masked[i] = payload[i] ^ mask[i % 4];

    this.socket.write(Buffer.concat([header, mask, masked]));
  }

  close() {
    try {
      this.socket.end();
    } catch {
      /* already gone */
    }
  }
}

function connectWebSocket(wsUrl) {
  return new Promise((resolve, reject) => {
    const u = new URL(wsUrl);
    const key = crypto.randomBytes(16).toString('base64');
    const socket = net.connect(Number(u.port), u.hostname, () => {
      socket.write(
        `GET ${u.pathname}${u.search} HTTP/1.1\r\n` +
          `Host: ${u.host}\r\n` +
          'Upgrade: websocket\r\n' +
          'Connection: Upgrade\r\n' +
          `Sec-WebSocket-Key: ${key}\r\n` +
          'Sec-WebSocket-Version: 13\r\n\r\n',
      );
    });

    socket.once('error', reject);

    // Consume the HTTP 101 response, then hand the raw socket to MiniSocket
    // with any bytes that arrived in the same packet already buffered.
    let handshake = Buffer.alloc(0);
    const onData = (chunk) => {
      handshake = Buffer.concat([handshake, chunk]);
      const end = handshake.indexOf('\r\n\r\n');
      if (end === -1) return;
      const head = handshake.subarray(0, end).toString('utf8');
      if (!/HTTP\/1\.1 101/.test(head)) {
        socket.removeListener('data', onData);
        return reject(new Error(`websocket upgrade failed:\n${head}`));
      }
      socket.removeListener('data', onData);
      const ms = new MiniSocket(socket);
      const leftover = handshake.subarray(end + 4);
      if (leftover.length) {
        ms.buffer = leftover;
        queueMicrotask(() => ms.drain());
      }
      resolve(ms);
    };
    socket.on('data', onData);
  });
}

// ── Chrome ────────────────────────────────────────────────────────────────

const CHROME_CANDIDATES = [
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Google/Chrome/Application/chrome.exe',
  '/usr/bin/google-chrome',
  '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
];

export function findChrome() {
  // CHROME_PATH must win BEFORE the candidate scan, not after it — otherwise an
  // install in an unusual location throws "Chrome not found" even though the
  // env var that exists to solve that is set.
  if (process.env.CHROME_PATH) {
    if (!fs.existsSync(process.env.CHROME_PATH)) {
      throw new Error(`CHROME_PATH is set to "${process.env.CHROME_PATH}" but nothing is there.`);
    }
    return process.env.CHROME_PATH;
  }

  const found = CHROME_CANDIDATES.find((p) => fs.existsSync(p));
  if (!found) throw new Error('Chrome not found. Set CHROME_PATH or install Chrome.');
  return found;
}

async function waitForDevTools(port, timeoutMs = 20000) {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    try {
      const res = await fetch(`http://127.0.0.1:${port}/json/version`);
      if (res.ok) return await res.json();
    } catch {
      /* not up yet */
    }
    if (Date.now() > deadline) throw new Error('Chrome DevTools did not come up in time');
    await new Promise((r) => setTimeout(r, 150));
  }
}

export async function launchChrome({ port = 9333 } = {}) {
  const userDataDir = fs.mkdtempSync(path.join(os.tmpdir(), 'craftnow-cdp-'));
  const proc = spawn(
    findChrome(),
    [
      '--headless=new',
      `--remote-debugging-port=${port}`,
      `--user-data-dir=${userDataDir}`,
      '--no-first-run',
      '--no-default-browser-check',
      '--disable-extensions',
      '--disable-gpu',
      // Fonts matter here: the sweep measures Georgian text width, and a
      // missing font silently falls back to a narrower one and hides overflow.
      '--font-render-hinting=none',
      'about:blank',
    ],
    { stdio: 'ignore', detached: false },
  );

  await waitForDevTools(port);
  return {
    proc,
    port,
    async close() {
      try {
        proc.kill();
      } catch {
        /* already dead */
      }
      try {
        fs.rmSync(userDataDir, { recursive: true, force: true });
      } catch {
        /* Windows sometimes holds a lock briefly; the temp dir is disposable */
      }
    },
  };
}

// ── Page session ──────────────────────────────────────────────────────────

export async function openPage(port) {
  const res = await fetch(`http://127.0.0.1:${port}/json/new?about:blank`, { method: 'PUT' });
  const target = await res.json();
  const ws = await connectWebSocket(target.webSocketDebuggerUrl);

  let nextId = 1;
  const pending = new Map();
  const eventWaiters = [];

  ws.onmessage = (raw) => {
    let msg;
    try {
      msg = JSON.parse(raw);
    } catch {
      return;
    }
    if (msg.id && pending.has(msg.id)) {
      const { resolve, reject } = pending.get(msg.id);
      pending.delete(msg.id);
      msg.error ? reject(new Error(msg.error.message)) : resolve(msg.result);
      return;
    }
    for (let i = eventWaiters.length - 1; i >= 0; i--) {
      if (eventWaiters[i].method === msg.method) {
        eventWaiters[i].resolve(msg.params);
        eventWaiters.splice(i, 1);
      }
    }
  };

  function send(method, params = {}) {
    const id = nextId++;
    return new Promise((resolve, reject) => {
      pending.set(id, { resolve, reject });
      ws.send(JSON.stringify({ id, method, params }));
      setTimeout(() => {
        if (pending.has(id)) {
          pending.delete(id);
          reject(new Error(`CDP timeout: ${method}`));
        }
      }, 30000);
    });
  }

  function waitFor(method, timeoutMs = 20000) {
    return new Promise((resolve, reject) => {
      const waiter = { method, resolve };
      eventWaiters.push(waiter);
      setTimeout(() => {
        const i = eventWaiters.indexOf(waiter);
        if (i >= 0) {
          eventWaiters.splice(i, 1);
          reject(new Error(`timed out waiting for ${method}`));
        }
      }, timeoutMs);
    });
  }

  await send('Page.enable');
  await send('Runtime.enable');

  return {
    send,
    waitFor,
    close: () => ws.close(),

    async setViewport(width, height = 900) {
      await send('Emulation.setDeviceMetricsOverride', {
        width,
        height,
        deviceScaleFactor: 1,
        mobile: width < 768,
      });
    },

    async goto(url, { waitMs = 1200 } = {}) {
      const loaded = waitFor('Page.loadEventFired').catch(() => null);
      await send('Page.navigate', { url });
      await loaded;
      // Next.js hydrates after load; give client-rendered content time to paint.
      await new Promise((r) => setTimeout(r, waitMs));
    },

    async evaluate(expression) {
      const r = await send('Runtime.evaluate', {
        expression,
        returnByValue: true,
        awaitPromise: true,
      });
      if (r.exceptionDetails) throw new Error(r.exceptionDetails.text);
      return r.result.value;
    },

    async screenshot(file) {
      const r = await send('Page.captureScreenshot', { format: 'png' });
      fs.writeFileSync(file, Buffer.from(r.data, 'base64'));
    },
  };
}
