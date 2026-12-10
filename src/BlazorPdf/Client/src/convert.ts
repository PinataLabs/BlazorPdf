import type { LoadSource } from "./types";

const NAMED_ZOOMS = new Set(["auto", "page-width", "page-fit", "page-actual"]);
export const MIN_SCALE = 0.1;
export const MAX_SCALE = 10;

export function isNamedZoom(value: string): boolean {
  return NAMED_ZOOMS.has(value);
}

export function parseZoom(value: unknown): string {
  if (typeof value === "string") {
    if (NAMED_ZOOMS.has(value)) return value;
    const scale = Number(value);
    if (value.trim() !== "" && Number.isFinite(scale) && scale >= MIN_SCALE && scale <= MAX_SCALE) {
      return String(scale);
    }
  }
  throw new RangeError(`Invalid zoom value: ${String(value)}`);
}

export function parseRotation(value: unknown): number {
  if (typeof value === "number" && Number.isInteger(value) && value % 90 === 0) {
    return ((value % 360) + 360) % 360;
  }
  throw new RangeError(`Rotation must be a multiple of 90: ${String(value)}`);
}

export function parsePage(value: unknown): number {
  if (typeof value === "number" && Number.isInteger(value) && value >= 1) return value;
  throw new RangeError(`Page must be a positive integer: ${String(value)}`);
}

export function parseEnum(value: unknown, max: number, name: string): number {
  if (typeof value === "number" && Number.isInteger(value) && value >= 0 && value <= max) return value;
  throw new RangeError(`Invalid ${name}: ${String(value)}`);
}

export function parseSource(value: unknown): LoadSource {
  const source = value as { url?: unknown; data?: unknown } | null;
  if (source && typeof source.url === "string" && source.url !== "") return { url: source.url };
  if (source && source.data instanceof Uint8Array) return { data: source.data };
  throw new TypeError("Load source needs a non-empty url or a Uint8Array data.");
}
