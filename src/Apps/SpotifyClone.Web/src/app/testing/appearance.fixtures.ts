/** Back to the default skin and theme. They're saved per device, so a spec that changes them cleans up after itself. */
export function resetAppearance(): void {
  localStorage.clear();
  document.cookie = 'stopify-appearance=; Path=/; Max-Age=0';
}
