# Web releases

Push a tag matching `v*` on a commit reachable from `main` to build that commit and publish it to the `sokoban-3d` Cloudflare Pages project. The first release creates the Direct Upload project if needed.

Use **Actions → Web → Run workflow** to test without deploying. Leave the build number empty to start a build, or enter an existing Unity build number to check its result and download the archive again.

## Unity Build Automation

Connect the Git repository to `sokoban_3d` with a read-only deploy key. Configure the `webgl-main` target as follows.

- WebGL, branch `main`, Auto-build off
- Windows 11 24H2, Windows Micro (`win11_micro_v1`)
- Match the Editor version in `ProjectSettings/ProjectVersion.txt`. Update the target manually when upgrading Unity. Git connections do not support automatic detection.
- Run `Tools/CI/pre-build.sh` before starting Unity and fail the build on script errors.

The organization number, project GUID and target ID are in `build-web.sh`.

## GitHub Actions secrets

- `UNITY_SERVICE_ACCOUNT_KEY_ID` and `UNITY_SERVICE_ACCOUNT_SECRET_KEY` from a service account with the Automation User role on this project.
- `CLOUDFLARE_ACCOUNT_ID` and `CLOUDFLARE_API_TOKEN` for the destination account with Cloudflare Pages read and write access. Renew the token before it expires.
