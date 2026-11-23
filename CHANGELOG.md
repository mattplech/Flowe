# Changelog

Every release of Flowe is listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and releases are numbered with [Semantic Versioning](https://semver.org/). Breaking changes are marked **Breaking**.

## [Unreleased]

### Added

- The project skeleton: the .NET solution with its layers, the React web app, a Docker image and Compose file, CI on GitHub Actions, and architecture, integration and end-to-end tests.
- The app migrates its database at startup and serves requests with a database role that can't change the schema.
- A health endpoint, `/health`, and the `flowe healthcheck` command that Compose uses.

### Security

- The app refuses to start with the published development password of the database owner unless its public URL (`FLOWE_PUBLIC_BASE_URL`, new) is a local address.
- The PostgreSQL superuser can sign in only from inside the database container, never over the network.
