# Security policy

## Supported versions

Security reports are welcome for the `1.0.0` source line. No service-level agreement or response deadline is promised.

## Reporting a vulnerability

Please report suspected vulnerabilities privately through
[GitHub security advisories](https://github.com/sunmeat/scribe/security/advisories/new).
Include a minimal reproducer, the affected version, the expected impact and a sanitized description. Do not include real secrets, private documents or personal data. If GitHub private advisories are unavailable, contact the maintainer through the [GitHub profile](https://github.com/sunmeat) without posting details publicly.

## Security status of 1.0.0

The 1.0.0 codebase includes resource limits, ZIP pre-validation, cross-run template handling without code evaluation, HTML escaping, optional CSV formula-injection protection, formula guards and a strict export mode. Tests cover these mechanisms and generated OOXML is checked with the Open XML SDK validator.

This is **not** a claim that arbitrary untrusted documents can be processed safely. Office formats are complex, third-party XML, font and graphics parsers are involved, and no independent penetration test or formal audit has been performed. The project provides defense-in-depth checks, not a certification. Do not expose document processing directly to anonymous untrusted input without rate limits, resource quotas, up-to-date dependencies and, for high-risk workloads, process or container isolation.

## Design rules

- Macros, embedded OLE objects and external documents are never executed.
- ZIP entries are checked for traversal paths, declared size and compression ratios before Open XML parsing.
- Templates support property paths, format strings and default values only; no C#, reflection invocation, JavaScript or shell commands are evaluated.
- HTML output escapes user text. Raw HTML is not accepted from untrusted input.
- SVG images are rejected as embedded image blocks.
- External processes and network fetches are not used by the core renderers.
- CSV formula protection is opt-in and changes only the serialized text representation (prefixes risky string fields with an apostrophe).
- Generated PDF text uses embedded DejaVu fonts. The PDF renderer does not claim tagged PDF or PDF/A/PDF/UA conformance.

## Dependency security

`NuGetAuditMode` is set to `all`. CI runs a vulnerability audit. PDFsharp is pinned to the MIT-licensed `6.2.4` release because `6.5.x` changed to AGPL-3.0-only and a commercial license component. `System.Security.Cryptography.Pkcs` is overridden to the patched `8.0.2` version to avoid a known vulnerability in the transitive `8.0.1` dependency.

See [THIRD-PARTY-NOTICES.md](https://github.com/sunmeat/scribe/blob/main/THIRD-PARTY-NOTICES.md) and [docs/security.md](https://github.com/sunmeat/scribe/blob/main/docs/security.md).
