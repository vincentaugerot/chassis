/** Whether the application runs installed, as an application of the phone or the computer, rather than in a tab of the browser. */
export function runsInstalled(): boolean {
  return (
    typeof window !== 'undefined' &&
    window.matchMedia?.('(display-mode: standalone)').matches === true
  );
}
