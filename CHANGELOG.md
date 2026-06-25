# Changelog

All notable changes to the Modiva .NET SDK are documented here. This project
adheres to [Semantic Versioning](https://semver.org/).

## [0.1.0] - 2026-06-25

Initial release.

### Added
- `ModivaClient` with `.Connections`, `.Social` (`.Posts` / `.Comments` /
  `.Messages` / `.Analytics`) and `.Tools` resources.
- Configuration via `ModivaOptions` with `MODIVA_API_KEY` / `MODIVA_BASE_URL`
  environment fallbacks.
- Typed exception taxonomy under `ModivaException` (`BadRequestException`,
  `AuthenticationException`, `PermissionException`, `NotFoundException`,
  `ConflictException`, `RateLimitException`, `ServerException`,
  `ConnectionException`), each carrying `Status`, `Code`, `Message`, `Details`
  and `RequestId`.
- Automatic retries on `429`/`5xx`/transport errors with exponential backoff
  honoring `Retry-After`; `Idempotency-Key` on create calls.
- `ListAllAsync` auto-pager returning `IAsyncEnumerable<T>`.
- Static `Webhooks.Verify` / `Webhooks.ConstructEvent` helpers with constant-time
  signature comparison and replay protection.
