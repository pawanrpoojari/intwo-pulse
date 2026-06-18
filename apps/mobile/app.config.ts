import { ConfigContext, ExpoConfig } from "expo/config";

const apiAppId = process.env.EXPO_PUBLIC_API_APP_ID ?? "1c7e89ef-3e17-44ba-a3e7-b61ee51db999";
const mobileClientId =
  process.env.EXPO_PUBLIC_MOBILE_CLIENT_ID ?? "77c8311c-c821-4dd8-ad62-9ba8b117d127";
const apiBaseUrl = process.env.EXPO_PUBLIC_API_BASE_URL ?? "http://localhost:5140";

export default ({ config }: ConfigContext): ExpoConfig => ({
  ...config,
  name: "Intwo Pulse",
  slug: "intwo-pulse",
  version: "1.0.0",
  orientation: "portrait",
  scheme: "intwopulse",
  icon: "./assets/icon.png",
  userInterfaceStyle: "light",
  splash: {
    image: "./assets/icon.png",
    resizeMode: "contain",
    backgroundColor: "#F26522",
  },
  newArchEnabled: true,
  ios: {
    supportsTablet: true,
    bundleIdentifier: "com.intwo.pulse",
  },
  android: {
    package: "com.intwo.pulse",
    adaptiveIcon: {
      foregroundImage: "./assets/adaptive-icon.png",
      backgroundColor: "#F26522",
    },
  },
  plugins: ["expo-router", "expo-secure-store", "expo-web-browser", "@react-native-community/datetimepicker"],
  experiments: {
    typedRoutes: true,
  },
  extra: {
    apiAppId,
    mobileClientId,
    apiBaseUrl,
  },
});
