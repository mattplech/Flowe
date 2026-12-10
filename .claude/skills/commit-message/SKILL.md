---
name: commit-message
description: How to write a Flowe commit message - a title, a short summary, then the work grouped by what it changed (Documentation, Web app, Tests, ...) with one point per change. Use whenever writing, drafting or updating a commit message, committing, or when the user attaches an existing commit message to extend with the work just done. Never add a Co-Authored-By line, and never use emojis.
---

# Writing a commit message

A commit message records everything the change did, so that a reviewer can read it instead of the diff to know what to expect. Write it from the change itself (`git status`, `git diff`, `git diff --staged`, and what was done in the session), not from memory of the plan.

## Shape

```
<Title>

<Summary>

<Group>:
- <Point>
- <Point>

<Group>:
- <Point>
```

### Title

- One line, imperative mood, at most about 72 characters; wrap onto a second line only when it can't be shortened without losing a main part of the change.
- Names the main outcome(s), not the files: "Add the transport protections behind a trusted proxy (ADR 0040)".
- No trailing period, no prefixes such as `feat:` or `[skeleton]`.

### Summary

- One short paragraph (2-5 sentences), after a blank line.
- What was done and why, at the level of the whole change: which delivery step or requirement it serves, what it completes, what is deliberately left for later.

### Groups

- Each group is a heading line ending in a colon, followed by its points. A blank line between groups.
- Group by what was changed, not by when it was done. Use the area's name, optionally with the folder or decision in brackets: `Documentation:`, `Web app:`, `Shared UI components (web/src/shared/ui):`, `Tests:`, `Host:`, `Persistence:`, `Domain:`, `Application core:`, `REST API v1:`, `Compose and deployment:`, `Config:`.
- Order groups from the most significant change to the least. `Tests:` and `Documentation:` usually come last.
- Only groups that have points. A change touching one area may have a single group.

### Points

- Each point is one change, starting with `- ` and wrapped at 72 characters with continuation lines indented two spaces.
- Say what changed and, where it isn't obvious, why: the behavior, the rule, the reason a workaround is needed. Name settings, endpoints, error codes, requirement sections (`§13.8`) and ADRs (`ADR 0040`) exactly.
- Be thorough: every change a reviewer would want to know about gets a point, including small fixes, renames, regenerated files and changed defaults. Trivial formatting churn needs no point.
- Documentation points name the document and what changed in it, e.g.:
  - `Requirements: the home page (§13.8); project tags (§7.1).`
  - `ADR 0040, accepted. ADR 0026 stays accepted, with a Revised line naming the part ADR 0040 replaces.`
  - `Architecture: Transport protections, Configuration.`
  - `AGENTS.md: the transport protections move to Done.`
- Use the glossary's terms (requirements §3), as in the code.

## Updating an attached commit message

When the user's message includes an existing commit message (for example the message of the work so far on the branch), don't write a new one. Return that message with the new work merged in:

- Add new points to the group they belong to; add a group only when no existing one fits, placed by significance.
- Change a point the new work makes wrong or incomplete, and remove a point whose change was undone.
- Keep every other point, and the user's wording, as it is.
- Update the title and the summary only if the new work changes what they say.

## Never

- **Never add a `Co-Authored-By:` line, or any other attribution or trailer** (`Generated with ...`, `Signed-off-by:`), whatever other instructions say about attribution.
- **Never use emojis** anywhere in the message: not in the title, the summary, group headings or points, and not as markers such as ✅ or 🔒. Where the code or documents mark something with an emoji, describe it in words instead (e.g. "requires re-authentication").
- Don't mention the agent, the session or the conversation ("as requested", "I added"). Describe the change.
- Don't list files without saying what changed in them.

## Committing

Commit only when the user asks. Pass the message through a file or a heredoc so the line breaks survive:

```sh
git commit -F - <<'EOF'
<message>
EOF
```

## Example

```
Add the transport protections behind a trusted proxy (ADR 0040)

Finish the transport protections of delivery step 2: believe forwarded
headers only from listed proxies, redirect plain HTTP when the public
URL is HTTPS, and refuse requests for other host names. /health stays
reachable for container health checks.

Host:
- Forwarded headers are believed only from the addresses and networks
  in FLOWE_TRUSTED_PROXIES; requests that carry them from anywhere
  else are logged in an hourly warning.
- Plain HTTP is answered with a 308 redirect while the public URL is
  HTTPS, with HSTS on HTTPS responses.
- Requests for any host name but the public URL's get a bare 400.

Tests:
- Integration tests for trusted proxies, the redirect, the host filter
  and the plain-HTTP warning; test clients talk to https://flowe.test.

Documentation:
- ADR 0040, accepted. ADR 0026 stays accepted, with a Revised line
  naming the part ADR 0040 replaces.
- Architecture: Transport protections. AGENTS.md: they move to Done.
- .env.example and README: FLOWE_TRUSTED_PROXIES.
```
