import { ThemeProvider } from "@/providers/ThemeProvider";
import "./globals.css";

export default function RootLayout({
  children,
}: Readonly<{ children: React.ReactNode }>) {
  return (
    <html
      lang="en"
      className="h-full"
      suppressHydrationWarning
    >
      <head>

      </head>

      <body className="flex min-h-screen flex-col">

        <ThemeProvider>
          {children}
        </ThemeProvider>
      </body>
    </html>
  );
}