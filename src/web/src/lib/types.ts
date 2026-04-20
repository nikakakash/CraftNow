// Shim: preserves `import { X } from '@/lib/types'` for existing callers.
// Domain types live under ./types/*; new code should import from those modules
// directly (e.g. '@/lib/types/booking') so changes stay scoped.
export * from './types/index';
