# Workora release cycle

## Before implementation

Start a separate branch from current SIT for each feature or bug. Reserve the next unused ID in the [work register](TASKS.md) on that branch. Check open branches, pull requests and prior releases for collisions first. Never reuse a retired ID. Keep existing backlog references such as F04 alongside the new IDs.

| Type | First ID | Example branch |
| --- | --- | --- |
| Feature | WK-FE-001 | feature/WK-FE-001-company-profile |
| Bug | WK-BG-001 | bugfix/WK-BG-001-session-expiry |

Increment each sequence independently. Include the ID in commits, PRs, test evidence and release notes. Update the register at each stage.

## Approval and testing

Use repeating ten-calendar-day cycles. Day 1 is the first approved SIT integration of the initial cycle. Record the start and planned dates in the register. Continue daily SIT work while UAT tests a frozen batch.

1. **SIT, daily as needed.** Build and test on the work branch. Show the owner the changes and results. After explicit approval, merge directly into sit without a PR. Verify CI, the live deployment, affected workflows and regression tests.
2. **UAT, day 5.** List the tested SIT revision, included IDs and results. After separate owner approval, merge directly into uat without a PR. Preserve environment-specific workflows, database settings and secrets. Verify the deployed batch in UAT and record acceptance results and the exact revision.
3. **PROD, day 10.** Allow at least five calendar days after UAT deployment. Prepare a release branch targeting prod with only the tested batch and PROD configuration. Open a PR with the notes below and request explicit owner approval. Merge only after approval and passing checks. Never push directly to prod. Verify live health, authentication and changed workflows. Publish the GitHub Release with the notes and tag the merged revision.

Repeat on days 15 and 20, then every ten days. Dates are review windows. Skip a window if approval or tests are missing. Keep later SIT changes for the next batch. Changed scope requires fresh testing and approval. Record the approving decision and tested revision at each gate.

## PROD pull request and release notes template

- Version, date, PR link and tested UAT revision
- Features shipped, each with WK-FE ID and user-visible impact
- Bugs fixed, each with WK-BG ID and corrected behavior
- SIT and UAT test results and outstanding limitations
- Migration or configuration steps and rollback plan
- Post-deployment verification results once available
