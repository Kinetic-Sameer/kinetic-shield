# Security policy

Kinetic Shield handles audit evidence for small businesses, so the security of the app itself is part of the product.

## Reporting a vulnerability

Please report vulnerabilities privately through GitHub's **Report a vulnerability** button on the Security tab of this repository. Do not open a public issue. You can expect a first reply within 7 days.

## Supported versions

Only the latest release is supported until v1.0.

## What the app does to stay secure

- Secrets live in user secrets or environment variables, never in the repo
- Short-lived JWT access tokens, rotating refresh tokens in HttpOnly cookies, rate-limited login
- Security headers and a strict CORS policy
- Evidence uploads checked by content type and size, stored outside the web root, hashed with SHA-256
- Append-only audit trail of every change
- Shop owners can only ever read their own shop's data, proven by integration tests
- Dependency scanning on every pull request

An OWASP ASVS level 1 review will be recorded here before v0.1.0.
