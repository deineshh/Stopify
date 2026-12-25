import { ApplicationRef, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DownloadStatus } from '@data/models/download.models';
import { Downloads } from '@data/services/downloads/downloads.service';
import { DownloadButton } from './download-button';
import { provideTestDefaults } from '../../../testing/test-providers';

@Component({
  imports: [DownloadButton],
  template: `<button [appDownloadButton]="{ kind: 'album', id: 'a1' }" name="Gorilla"></button>`,
})
class Host {}

describe('DownloadButton', () => {
  const status = signal<DownloadStatus | null>(null);
  const downloads = { status: () => status(), add: vi.fn(async () => undefined), remove: vi.fn(async () => undefined) };

  function setup(initial: DownloadStatus | null) {
    vi.clearAllMocks();
    status.set(initial);
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), { provide: Downloads, useValue: downloads }] });
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    return { fixture, button: (fixture.nativeElement as HTMLElement).querySelector('button')! };
  }

  afterEach(() => {
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  });

  it('downloads', () => {
    const { fixture, button } = setup(null);
    expect(button.title).toBe('Download Gorilla');
    expect(button.getAttribute('aria-pressed')).toBe('false');
    button.click();
    expect(downloads.add).toHaveBeenCalledWith({ kind: 'album', id: 'a1' });

    status.set({ state: 'downloading', progress: 0.47 });
    fixture.detectChanges();
    expect(button.classList).toContain('waiting');
    expect(button.querySelector('[role="status"]')?.textContent).toBe('Downloading Gorilla, 40%');
    status.set({ state: 'done', progress: 1 });
    fixture.detectChanges();
    expect(button.classList).toContain('done');
    expect(button.querySelector('[role="status"]')).toBeNull();
  });

  it('removes the download once confirmed', () => {
    const { button } = setup({ state: 'done', progress: 1 });
    const confirm = (selector: string) => {
      TestBed.inject(ApplicationRef).tick();
      document.querySelector<HTMLButtonElement>(`[role="alertdialog"] ${selector}`)!.click();
    };
    expect(button.title).toBe('Remove Gorilla from downloads');
    button.click();
    confirm('.dialog__btn--secondary');
    expect(downloads.remove).not.toHaveBeenCalled();
    button.click();
    confirm('.dialog__btn--danger');
    expect(downloads.remove).toHaveBeenCalledWith({ kind: 'album', id: 'a1' });
  });
});
