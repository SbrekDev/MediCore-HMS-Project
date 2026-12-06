import { RouterProvider } from 'react-router';
import { router } from './routes';
import { QueryProvider } from './providers/QueryProvider';
import { ToastProvider } from './components/ui/toast';

export function App() {
  return (
    <QueryProvider>
      <ToastProvider>
        <RouterProvider router={router} />
      </ToastProvider>
    </QueryProvider>
  );
}
