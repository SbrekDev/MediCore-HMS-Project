import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, screen, act } from '@testing-library/react';
import { ToastProvider, useToast } from '../components/ui/toast';

function Trigger() {
  const { showToast } = useToast();
  return (
    <button type="button" onClick={() => showToast('hello')}>
      show
    </button>
  );
}

describe('ToastProvider timer cleanup', () => {
  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it('clears pending dismiss timers on unmount', () => {
    vi.useFakeTimers();
    const clearSpy = vi.spyOn(window, 'clearTimeout');

    const { unmount } = render(
      <ToastProvider>
        <Trigger />
      </ToastProvider>
    );

    act(() => {
      screen.getByRole('button', { name: 'show' }).click();
    });
    expect(screen.getByText('hello')).toBeInTheDocument();

    // The dismiss timer is scheduled; unmounting must clear it.
    unmount();
    expect(clearSpy).toHaveBeenCalled();

    // Advancing time must not throw a state-update-after-unmount error.
    vi.runAllTimers();
  });
});
