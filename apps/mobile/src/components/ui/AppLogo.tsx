import { Image, StyleSheet, type ImageStyle, type StyleProp } from "react-native";

const logoSource = require("../../../assets/images/logo.png");

interface AppLogoProps {
  size?: number;
  style?: StyleProp<ImageStyle>;
}

export function AppLogo({ size = 48, style }: AppLogoProps) {
  return (
    <Image
      source={logoSource}
      accessibilityLabel="Intwo Pulse"
      style={[styles.logo, { width: size, height: size }, style]}
    />
  );
}

const styles = StyleSheet.create({
  logo: {
    resizeMode: "contain",
  },
});
