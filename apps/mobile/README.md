# Intwo Pulse Mobile App

Expo SDK 56 + React Native + TypeScript + Expo Router.

## Prerequisites

- Node.js 22+ (Expo SDK 56 requirement)
- [Expo Go](https://expo.dev/go) on your phone (Android or iOS)
- Intwo Pulse API running locally (or reachable on your LAN)

## Install and start (Windows PowerShell)

Paste into PowerShell:

```powershell
cd c:\Scripts\intwo-pulse\apps\mobile
npm install
npx expo install --fix
npm start
```

When the Metro menu appears, scan the QR code with **Expo Go** (Android camera or Expo Go app; iOS Camera app or Expo Go).

**Open in browser/dev tools:** the terminal shows `exp://…` — Expo Go on your phone must be on the **same Wi‑Fi** as your PC.

## API URL on a physical phone

`localhost` on your phone means the phone itself, not your PC. Edit `.env`:

```env
EXPO_PUBLIC_API_BASE_URL=http://YOUR-PC-LAN-IP:5140
```

Example: `http://192.168.1.42:5140` (find yours with `ipconfig` in PowerShell).

Restart Metro after changing `.env`.

## Microsoft Entra — redirect URI (required)

On the **Intwo Pulse Mobile** app registration (`77c8311c-c821-4dd8-ad62-9ba8b117d127`):

1. Go to **Authentication**
2. **Add a platform** → **Mobile and desktop applications**
3. Add this **exact** redirect URI:

```
intwopulse://auth
```

4. Also enable **Allow public client flows** → Yes (needed for PKCE / mobile auth code flow)

### Expo Go redirect URI

When running in Expo Go, add the URI shown on the login screen dev box, for example:

```
exp://192.168.1.215:8081/--/auth
```

The `/auth` path is handled by `app/auth.tsx` (OAuth callback).

## Scopes

The app requests only:

- `api://1c7e89ef-3e17-44ba-a3e7-b61ee51db999/access_as_user`
- `openid`, `profile`, `email`, `offline_access` (for refresh tokens)

## Architecture

| Path | Purpose |
|------|---------|
| `src/auth/IAuthProvider.ts` | Swappable auth interface |
| `src/auth/ExpoAuthSessionProvider.ts` | Default: expo-auth-session + PKCE + SecureStore |
| `src/auth/MsalAuthProvider.stub.ts` | Future native MSAL swap (dev build only) |
| `src/api/client.ts` | Bearer token, 401 refresh retry, 403 plain-language message |
| `src/theme/tokens.ts` | Brand tokens (no hardcoded colors in screens) |
| `app/index.tsx` | Login |
| `app/(app)/dashboard.tsx` | Dashboard placeholder |
| `app/(app)/pr/index.tsx` | Purchase Requisitions placeholder |

## Auth provider swap (later)

Change one line in `src/auth/AuthContext.tsx` to use `MsalAuthProvider` instead of `ExpoAuthSessionProvider` when you move to a development build with `react-native-msal`.
