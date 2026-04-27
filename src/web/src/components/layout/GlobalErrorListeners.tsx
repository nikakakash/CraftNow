'use client';

import { useEffect } from 'react';

/**
 * Catch-all for runtime errors that React's error boundary doesn't see:
 *
 *   - Unhandled promise rejections — every fire-and-forget `.catch(...)` we
 *     forgot, every `await` that threw and wasn't caught upstream.
 *   - Synchronous errors in event handlers, setTimeout callbacks, etc. that
 *     React doesn't own. (React only catches errors thrown during render,
 *     in lifecycle methods, and in effects.)
 *
 * Both end up on `console.warn` today. When we add a real observability
 * layer (Sentry / LogRocket / Datadog RUM), wiring it in here is one
 * function call — every uncaught error in the app already flows through
 * these handlers.
 *
 * Mounted once in the root layout; intentionally renders nothing.
 */
export function GlobalErrorListeners() {
  useEffect(() => {
    if (typeof window === 'undefined') return;

    const onUnhandledRejection = (event: PromiseRejectionEvent) => {
      // event.reason is whatever the rejected promise carried — often an
      // Error, sometimes a string. Stringifying defensively.
      console.warn(
        '[unhandledrejection]',
        event.reason instanceof Error ? event.reason.message : event.reason,
        event.reason,
      );
      // Don't preventDefault — we want the browser's default DevTools
      // surfacing too. We just want a hook for telemetry.
    };

    const onError = (event: ErrorEvent) => {
      // ErrorEvent fires for sync errors that escape every other try/catch
      // (e.g. throws inside `setTimeout(() => { ... }, 0)`).
      console.warn('[window.onerror]', event.message, {
        filename: event.filename,
        lineno: event.lineno,
        error: event.error,
      });
    };

    window.addEventListener('unhandledrejection', onUnhandledRejection);
    window.addEventListener('error', onError);
    return () => {
      window.removeEventListener('unhandledrejection', onUnhandledRejection);
      window.removeEventListener('error', onError);
    };
  }, []);

  return null;
}
