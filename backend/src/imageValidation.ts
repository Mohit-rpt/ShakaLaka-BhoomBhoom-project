import { ApiError } from "./errors.js";

export const MAX_IMAGE_BYTES_FALLBACK = 4 * 1024 * 1024;

interface Signature {
  readonly mimeType: "image/png" | "image/jpeg";
  readonly bytes: ReadonlyArray<number>;
  readonly offset?: number;
}

const SIGNATURES: ReadonlyArray<Signature> = [
  { mimeType: "image/png", bytes: [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a] },
  { mimeType: "image/jpeg", bytes: [0xff, 0xd8, 0xff] },
];

/** Sniff the real type from the bytes; the declared content type is not trusted. */
export function sniffImageType(buffer: Buffer): "image/png" | "image/jpeg" | null {
  for (const signature of SIGNATURES) {
    if (buffer.length < signature.bytes.length) continue;
    let matches = true;
    for (let i = 0; i < signature.bytes.length; i++) {
      if (buffer[i] !== signature.bytes[i]) {
        matches = false;
        break;
      }
    }
    if (matches) return signature.mimeType;
  }
  return null;
}

export interface ValidatedImage {
  readonly buffer: Buffer;
  readonly mimeType: "image/png" | "image/jpeg";
}

/**
 * Validate the upload the way the contract promises: declared type, decoded
 * size and real file contents all have to agree before any model is called.
 */
export function validateImage(
  file: { buffer: Buffer; mimetype: string; size: number } | undefined,
  maxBytes: number,
): ValidatedImage {
  if (!file || !file.buffer || file.size === 0) {
    throw ApiError.invalidImage("No drawing was included. Please draw something and try again.");
  }

  if (file.size > maxBytes) {
    const mb = Math.round((maxBytes / (1024 * 1024)) * 10) / 10;
    throw ApiError.invalidImage(`The drawing is too large. Keep it under ${mb} MB.`);
  }

  const declared = file.mimetype.toLowerCase();
  if (declared !== "image/png" && declared !== "image/jpeg") {
    throw ApiError.unsupportedMedia("Only PNG and JPEG drawings are accepted.");
  }

  const actual = sniffImageType(file.buffer);
  if (actual === null) {
    throw ApiError.invalidImage("That file is not a readable PNG or JPEG image.");
  }
  if (actual !== declared) {
    throw ApiError.invalidImage("The drawing's file type does not match its contents.");
  }

  return { buffer: file.buffer, mimeType: actual };
}
