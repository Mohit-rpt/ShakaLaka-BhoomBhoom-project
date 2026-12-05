/**
 * Every failure the app can see is one of the codes in docs/API_CONTRACT.md.
 * Anything unexpected becomes internal_error, and its detail is only logged,
 * never sent to a child's device.
 */
export type ErrorCode =
  | "invalid_image"
  | "unsupported_media"
  | "unrecognized"
  | "rate_limited"
  | "upstream_error"
  | "internal_error"
  | "not_found";

const STATUS_BY_CODE: Record<ErrorCode, number> = {
  invalid_image: 400,
  unsupported_media: 415,
  unrecognized: 422,
  rate_limited: 429,
  upstream_error: 502,
  internal_error: 500,
  not_found: 404,
};

export class ApiError extends Error {
  readonly code: ErrorCode;
  readonly status: number;
  /** True when `message` is safe to show to the app (never a stack trace). */
  readonly publicMessage: string;

  constructor(code: ErrorCode, publicMessage: string, options?: { cause?: unknown }) {
    super(publicMessage, options);
    this.name = "ApiError";
    this.code = code;
    this.status = STATUS_BY_CODE[code];
    this.publicMessage = publicMessage;
  }

  static unrecognized(message: string): ApiError {
    return new ApiError("unrecognized", message);
  }

  static upstream(message: string, cause?: unknown): ApiError {
    return new ApiError("upstream_error", message, { cause });
  }

  static invalidImage(message: string): ApiError {
    return new ApiError("invalid_image", message);
  }

  static unsupportedMedia(message: string): ApiError {
    return new ApiError("unsupported_media", message);
  }
}
