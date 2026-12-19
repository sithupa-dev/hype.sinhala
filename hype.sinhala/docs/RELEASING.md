# Preparing a Windows release

The source tree, portable build and release notes are separate. Keep build outputs out of Git.

## Local release

1. Update both version attributes in `src/Program.cs`, the version in `assets/app.manifest`, the README filenames, release notes and changelog together.
2. From the project root, run `pwsh -NoProfile -File .\build.ps1 -Screenshots`. All checks must pass. The icon is already supplied. To regenerate it after editing the vector mark, run `pwsh -STA -File .\tools\MakeIcon.ps1`.
3. Inspect `build/previews/`. Update the selected screenshots in `docs/`. Check the sample with FM Abhaya and with raw codes.
4. Extract the ZIP in `dist/` into a clean folder. Type `sixhala` one letter at a time. Check that `x` adds ං and that **Convert** copies `isxy,`. Switch back to **Unicode font** and check that සිංහල remains. Check the FM view with and without a compatible font if available.
5. Commit the source and updated documentation. Use the repository's **Releases** page to draft a release targeting that commit. For version 1.1.0 use tag `v1.1.0` and title `hype.sinhala v1.1.0`. Paste the contents of `docs/RELEASE_NOTES.md`.
6. Attach the Windows ZIP and `SHA256SUMS.txt` produced in the same build. Preview the release and publish when ready.

## GitHub Actions

The **Windows checks** workflow runs on pushes to main and pull requests. The separate **Draft Windows release** workflow is manual.

1. Push the project with its `.github/workflows` folder to the default branch.
2. Go to **Actions → Draft Windows release → Run workflow** and select the default branch.
3. Review the draft under **Releases**. The workflow uses the version in the compiled executable. It only creates a draft. It will fail if that version already has a release.
4. Check the notes and both files before choosing **Publish release**.

GitHub Actions must be enabled with permission to create releases. For restricted repositories use the local release steps. A new build can have a different checksum. Always distribute the ZIP with its matching checksum.

## Preflight

- Confirm the desired project name, repository visibility and licensing terms.
- Keep personal documents, local font files and private keys out of the repository.
- Confirm that the notes describe the signature status of the actual binary.
- If signing a build, sign before making the ZIP and recalculate the checksum.
- Review [the GitHub CLI release command](https://cli.github.com/manual/gh_release_create) and [workflow permissions](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#permissions) for automation details.

