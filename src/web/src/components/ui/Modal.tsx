"use client";

import { type ReactNode, useEffect } from "react";

interface ModalProps {
  isOpen: boolean;
  onClose: () => void;
  title: string;
  children: ReactNode;
}

/**
 * Editorial modal. Paper panel with hairline border, serif title, no
 * drop-shadow. The backdrop is a low-opacity ink wash rather than a heavy
 * black — fits the warm-paper aesthetic.
 */
export function Modal({ isOpen, onClose, title, children }: ModalProps) {
  useEffect(() => {
    if (isOpen) {
      document.body.style.overflow = "hidden";
    } else {
      document.body.style.overflow = "";
    }
    return () => {
      document.body.style.overflow = "";
    };
  }, [isOpen]);

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-start justify-center overflow-y-auto p-4 py-8">
      {/* Backdrop — ink wash at 40% instead of pure black */}
      <div
        className="fixed inset-0"
        style={{ background: "rgba(14, 14, 14, 0.4)" }}
        onClick={onClose}
      />
      {/* Panel */}
      <div
        className="relative z-10 w-full max-w-[min(90vw,512px)] rounded-[14px] p-5 md:p-8 my-auto animate-scale-in"
        style={{
          background: "var(--paper)",
          border: "1px solid var(--line-soft)",
        }}
      >
        <div className="flex items-center justify-between mb-6">
          <h2
            className="serif font-normal m-0"
            style={{ fontSize: 'clamp(20px, 4vw, 28px)', lineHeight: 1.05, letterSpacing: "-0.02em", color: "var(--ink)" }}
          >
            {title}
          </h2>
          <button
            onClick={onClose}
            className="rounded-full p-1 transition-opacity hover:opacity-60"
            style={{ color: "var(--ink)" }}
            aria-label="Close"
          >
            <svg
              xmlns="http://www.w3.org/2000/svg"
              className="w-5 h-5"
              viewBox="0 0 20 20"
              fill="currentColor"
            >
              <path
                fillRule="evenodd"
                d="M4.293 4.293a1 1 0 011.414 0L10 8.586l4.293-4.293a1 1 0 111.414 1.414L11.414 10l4.293 4.293a1 1 0 01-1.414 1.414L10 11.414l-4.293 4.293a1 1 0 01-1.414-1.414L8.586 10 4.293 5.707a1 1 0 010-1.414z"
                clipRule="evenodd"
              />
            </svg>
          </button>
        </div>
        {children}
      </div>
    </div>
  );
}
