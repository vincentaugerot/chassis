# Security

## Supported versions

Chassis is in public preview: every package, .NET and npm, is released together under one `0.x` version. Only the latest preview receives security fixes. A fix ships as the next preview, for every package at once; an older preview is never patched.

| Version | Supported |
|---|---|
| The latest `0.x` preview, on NuGet and on npm under the dist-tag `next` | Yes |
| Any earlier preview | No: move to the latest one |

Until the first preview is published, fixes land on `main`.

## Reporting a vulnerability

Please do not open a public issue, pull request or discussion for a vulnerability.

Report it privately on GitHub: the **Security** tab of this repository, then **Report a vulnerability** ([direct link](https://github.com/vincentaugerot/chassis/security/advisories/new)). Only the maintainer sees the report. Please include:

- the package and its version;
- what an attacker can do, and under which conditions;
- the steps or the code that show it, if you have them.

You should get an answer within 7 days. Once the issue is confirmed, the fix is released as the next preview, and a GitHub security advisory is published with it, crediting you unless you would rather not be named.

## Scope

The packages built from this repository: `VincentAugerot.Chassis.*` on NuGet and `@vincentaugerot/chassis-*` on npm. A vulnerability in one of their dependencies belongs to that dependency's project; tell us anyway if Chassis uses it in a way that exposes applications, and we will move to a fixed version.

Dependencies are updated once a week by Dependabot, and every dependency, direct and transitive, must be under a permissive licence, checked by the CI on the version used (`tools/check-licenses.mjs`).
