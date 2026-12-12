# Security policy

## Reporting a vulnerability

Please report security vulnerabilities privately, not in a public issue, pull request or discussion.

Use GitHub's private vulnerability reporting: open the repository's **Security** tab and choose **Report a vulnerability**, or go to <https://github.com/mattplech/Flowe/security/advisories/new>. The report stays private between you and the repository's administrators.

A useful report says:

- what an attacker can do, and what they need first, such as an account with a certain role;
- how to reproduce it, with the version or commit;
- anything you know about a fix.

You will get an answer as soon as possible. The vulnerability is fixed in private, and the advisory is published together with the fix, crediting you unless you prefer otherwise.

## Supported versions

Flowe has no release yet. Fixes go into the `main` branch; once releases begin, the latest release is supported.

## Scope

Reports about the Flowe code in this repository are in scope, including its Docker image and Compose files. Weaknesses that come from running Flowe against the advice of [docs/self-hosting.md](docs/self-hosting.md), such as the development database password at a public address, are not vulnerabilities in Flowe. Vulnerabilities in a dependency belong to that project, unless Flowe uses it in a way that makes it exploitable.
