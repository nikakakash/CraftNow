// Barrel export for domain types. Existing imports from '@/lib/types' keep working
// via the shim at ../types.ts which re-exports from here. Prefer importing from the
// specific domain module (e.g. '@/lib/types/booking') in new code.
export * from './enums';
export * from './common';
export * from './auth';
export * from './craftsman';
export * from './booking';
export * from './job';
export * from './review';
export * from './messaging';
export * from './availability';
export * from './quote';
export * from './payment';
export * from './referral';
export * from './admin';
export * from './credit';
