# WARNET TYCOON 3D

Unity 6 Android landscape starter project for a first-person internet-cafe management simulator.

## Open and play

1. Open this repository with Unity **6000.0.32f1** or a compatible Unity 6 editor with Android Build Support, Android SDK/NDK tools, and OpenJDK installed.
2. Open `Assets/Scenes/Bootstrap.unity` and press Play. The scene creates a cafe, player, basic PC stations, and arriving customers at runtime.
3. Desktop controls: WASD to move, mouse to look. Android: left-side touch joystick to move and drag the right side to look.
4. Use the left navigation to buy equipment, manage rent/rooms, review finance, and save progress.

This repository is an evolving implementation, not a finished production game. No APK has been built or tested from this environment. Characters, room props, ambience, and UI are currently lightweight runtime-generated assets; there are no imported character animations or authored sound recordings yet.

## Unity and Android configuration

- Project editor version: `6000.0.32f1`.
- Build target: Android, landscape, ARM64. Set this in **File → Build Profiles** (or **Build Settings** in older Unity versions); add `Assets/Scenes/Bootstrap.unity` to the build scene list.
- Android modules, device testing, signing keystore, and release credentials are supplied by the developer and are not committed.
- Input System and UGUI packages are listed in `Packages/manifest.json`.

## Firebase client setup

Firebase Authentication email/password and owner-scoped Firestore save access use Firebase REST endpoints from the Unity client. No Firebase service-account key or admin password belongs in this project.

1. Create a Firebase project and register the Android app using the final application ID.
2. Enable **Authentication → Sign-in method → Email/Password** and create a Firestore database.
3. In Unity, create `Assets/Resources` if needed. In the Project window select **Create → Warnet Tycoon → Firebase Project Config** and save it as `Assets/Resources/FirebaseProjectConfig.asset`.
4. Set `WebApiKey` to the project's Firebase Web API key and `ProjectId` to the project ID. The API key is a public project identifier, not a privileged secret; restrict its API usage in Google Cloud.
5. Deploy `firebase/firestore.rules` with Firebase CLI: `firebase deploy --only firestore:rules` after selecting the correct Firebase project.
6. Configure `FunctionsBaseUrl` only after deploying the trusted admin functions described below.

The rules permit each signed-in user to access only their own save document and deny client role assignment. Admin account listing, reset, account disablement, auditing, and game-economy privileges require trusted server functions and are denied by Firestore rules. Admin Dashboard buttons call HTTPS functions but this repository does **not** yet include their backend implementation; those controls will not succeed until secure functions are deployed.

## Admin provisioning and security

- `duyzzadmin` is a requested initial admin username, not a built-in account. Register the account through Firebase Authentication and have a trusted operator grant the `ADMIN` custom claim using Firebase Admin SDK in a secure backend / one-time provisioning script.
- Do not grant roles from the Unity client, allow admin self-registration, hardcode an admin password, commit service-account credentials, or deploy a service-account key in the APK.
- Deliver temporary credentials out-of-band via a secure provisioning channel; require password reset after first sign-in and enable MFA where appropriate.
- Implement callable/HTTPS endpoints with Firebase ID-token verification, custom-claim authorization, input validation, rate limiting, and append-only audit records before enabling admin operations. The client hides protected controls until `verifyAdmin` confirms the server-side role, but the server must independently validate every request.

## Save behavior and current limitations

- Local JSON save is stored under `Application.persistentDataPath` and autosaved every 60 seconds; manual save is available in Settings.
- When authenticated and configured, the client attempts a UID-scoped Firestore save and compares UTC timestamps to choose the newer snapshot.
- Current snapshot records balance, daily totals, time, PC count, business level, reputation, and rent. **Only balance is currently restored to live gameplay** because manager migration/import APIs for the other progression fields are not implemented yet. Cloud conflict behavior and offline synchronization need device testing; this is not yet a complete production sync system.
- No account is created automatically. For cloud features, use the login/register panel after adding the Firebase config asset.

## Repository layout

- `Assets/Scripts/Core`, `Player`, `Camera`, `NPC`: runtime scene and first-person customer loop.
- `Assets/Scripts/Economy`, `Business`, `Building`, `Inventory`: local game systems.
- `Assets/Scripts/Authentication`, `Database`, `Admin`, `SaveSystem`, `UI`, `Audio`: account, persistence, admin client, navigation, and generated audio.
- `firebase/firestore.rules`: restrictive user-scoped database rules.
- `.github/workflows`: Unity build automation (configure Unity license secrets before running).

## Validation

No Unity editor/build environment was available during these commits. Open the scene in the specified editor and check the Console before attempting Android builds. Configure secrets and backend services before treating cloud saves or admin mode as production-ready.
