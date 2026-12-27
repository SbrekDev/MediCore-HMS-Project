import { RouterProvider } from 'react-router';
import { router } from './routes';
import { QueryProvider } from './providers/QueryProvider';
import { ToastProvider } from './components/ui/toast';
import { ThemeProvider } from './theme/ThemeContext';
import { LanguageProvider } from './i18n/LanguageContext';

export function App() {
  return (
    <ThemeProvider>
      <LanguageProvider>
        <QueryProvider>
          <ToastProvider>
            <RouterProvider router={router} />
          </ToastProvider>
        </QueryProvider>
      </LanguageProvider>
    </ThemeProvider>
  );
}
