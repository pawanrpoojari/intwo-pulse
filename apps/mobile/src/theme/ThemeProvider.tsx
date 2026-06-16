import { createContext, useContext, type ReactNode } from "react";
import { intwoTheme, type IntwoTheme } from "./tokens";

const ThemeContext = createContext<IntwoTheme>(intwoTheme);

export function ThemeProvider({ children }: { children: ReactNode }) {
  return <ThemeContext.Provider value={intwoTheme}>{children}</ThemeContext.Provider>;
}

export function useTheme(): IntwoTheme {
  return useContext(ThemeContext);
}
