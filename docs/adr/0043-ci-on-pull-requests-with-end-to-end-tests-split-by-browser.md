# 0043. CI on pull requests, with the end-to-end tests split by browser

- **Status:** Accepted (2026-12-07)
- **Date:** 2026-12-07
- **Related:** requirements §2.3, §2.5, §14.2 · architecture: [Continuous integration](../architecture.md#26-continuous-integration) · ADR 0024, ADR 0025

## Context

- ADR 0025 runs the CI workflow on every push and on every pull request. A push to a branch with an open pull request therefore starts the whole workflow twice: once for the branch and once for the pull request.
- The `e2e` job takes the longest, and every pull request waits for it. On one runner it builds the Docker image without any cache and downloads Chromium, Firefox and WebKit with their system packages. Then it runs seven Playwright projects (Chromium, Chromium in the dark theme, Firefox, WebKit and two phones, after the setup project).
- Every change reaches `main` through a pull request that must pass every CI job before it is merged (§2.5). The end-to-end tests catch what the other tests can't, such as Content Security Policy violations and touch dragging in WebKit, so they stay a condition for merging.

## Decision

- **Triggers:** every pull request, and every push to `main`. Pushes to other branches start no run of their own. §14.2 says the same.
- **The image is built once,** in the `e2e-image` job, with Docker Buildx and the layer cache in GitHub Actions' cache, so restoring npm and NuGet packages and pulling base images are reused while their inputs stay the same. The job tags the image with the name Compose gives it, `flowe-flowe`, and hands it on as a short-lived artifact.
- **The browsers run in three groups,** in the `e2e-browsers` matrix: Chromium (light and dark themes, the Android phone), Firefox, and WebKit (desktop and the iPhone). Each group loads the image, starts a Compose stack of its own with `docker compose up --no-build`, and runs the setup project before its own projects. One group's failure doesn't cancel the others.
- **The browsers are cached** per Playwright version and group. On a cache hit, only their system packages are installed.
- **One `e2e` job** reports the result of all groups, so branch protection requires a single check whatever the groups are.

## Alternatives considered

- **End-to-end tests only after merging into `main`.** Fastest for pull requests, but a regression would be found only once it is on `main`, and the condition for merging in §2.5 would no longer hold.
- **Keeping every push, with the pull request event only for pull requests from forks.** This keeps the old wording of §14.2. But on pull requests from the same repository the skipped jobs report as passed, and GitHub counts a skipped job as a passed required check.
- **Building the image in each browser group with the shared cache.** No artifact to pass on, but every change in the code rebuilds the web app and the backend three times, and three jobs write the same cache at once.
- **Splitting with Playwright's `--shard`.** It splits tests without regard to browsers, so every group would have to install all three engines.

## Consequences

- A branch without a pull request isn't checked by CI. `scripts/check.sh` runs everything locally, and opening a draft pull request starts CI.
- The image is built with `docker buildx` rather than by `docker compose up --build`, from the same Dockerfile and context. The stack still starts from Compose on a clean runner without a `.env` file (§2.3).
- A run of the end-to-end tests takes about as long as building the image plus the slowest group, instead of the image build plus all seven projects. It uses four runners instead of one.
- The setup project runs once in each group, three times per run instead of once.
