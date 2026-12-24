import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ApiError } from '@core/api/api-error';
import { PhotoUploadError } from '@data/services/photo-uploads.service';
import { ProfileService } from '@data/services/profile.service';
import { ProfileDialogs } from './profile-dialogs';
import { mockAuthStore } from '../../../testing/auth-store.mock';
import { TEST_USER } from '../../../testing/auth.fixtures';
import { provideTestDefaults } from '../../../testing/test-providers';

describe('EditProfileDialog', () => {
  beforeEach(() => {
    URL.createObjectURL = vi.fn(() => 'blob:preview');
    URL.revokeObjectURL = vi.fn();
  });

  afterEach(() => {
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  });

  async function settle() {
    TestBed.inject(ApplicationRef).tick();
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.inject(ApplicationRef).tick();
  }

  async function setup(user = TEST_USER) {
    TestBed.configureTestingModule({
      providers: [...provideTestDefaults(), mockAuthStore('authenticated', user).provider],
    });
    const profile = TestBed.inject(ProfileService);
    const steps: string[] = [];
    const step = (name: string) => () => {
      steps.push(name);
      return of(undefined);
    };
    const rename = vi.spyOn(profile, 'rename').mockImplementation(step('rename'));
    const changePhoto = vi.spyOn(profile, 'changePhoto').mockImplementation(step('photo'));
    const removePhoto = vi.spyOn(profile, 'removePhoto').mockImplementation(step('remove'));
    await TestBed.inject(ProfileDialogs).edit();
    await settle();
    return { steps, rename, changePhoto, removePhoto };
  }

  const $ = <T extends Element = HTMLElement>(selector: string) => document.querySelector<T & HTMLElement>(selector);
  const nameField = () => $<HTMLInputElement>('.dialog__input[name="name"]')!;
  function type(value: string) {
    nameField().value = value;
    nameField().dispatchEvent(new Event('input'));
  }
  function choosePhoto() {
    const input = $<HTMLInputElement>('input[type="file"][name="photo"]')!;
    Object.defineProperty(input, 'files', { configurable: true, value: [new File(['x'], 'me.png', { type: 'image/png' })] });
    input.dispatchEvent(new Event('change'));
  }
  async function save() {
    $('form.edit-profile')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await settle();
  }

  it('opens filled in, and closes without a request when nothing changed', async () => {
    const { steps } = await setup();
    expect($('[role="dialog"]')?.getAttribute('aria-labelledby')).toBe('edit-profile-title');
    expect(nameField().value).toBe('Aqua Studios');
    expect($('.photo-field__img')).toBeNull();
    expect($('.photo-field__remove')).toBeNull();
    await save();
    expect(steps).toEqual([]);
    expect($('.edit-profile')).toBeNull();
  });

  it('needs a name', async () => {
    await setup();
    type('  ');
    await settle();
    expect($<HTMLButtonElement>('.dialog__btn--primary')?.disabled).toBe(true);
    expect($('#edit-profile-name-hint')?.textContent).toContain('Enter a name for your profile.');
  });

  it('uploads the photo, then changes the name', async () => {
    const { steps, rename } = await setup();
    choosePhoto();
    type(' Aqua ');
    await settle();
    expect($('.photo-field__img')?.getAttribute('src')).toBe('blob:preview');
    await save();
    expect(steps).toEqual(['photo', 'rename']);
    expect(rename).toHaveBeenCalledWith('Aqua');
    expect($('.edit-profile')).toBeNull();
  });

  it('removes the photo', async () => {
    const { steps } = await setup({ ...TEST_USER, avatar: { imageId: 'me', width: 300, height: 300 } });
    expect($('.photo-field__img')?.getAttribute('src')).toBe('/images/me/image.webp');
    $<HTMLButtonElement>('.photo-field__remove')!.click();
    await settle();
    await save();
    expect(steps).toEqual(['remove']);
  });

  it('says what went wrong and stays open', async () => {
    const { rename, changePhoto } = await setup();
    changePhoto.mockReturnValue(throwError(() => new PhotoUploadError('upload', new ApiError(400, 'Bad', 'Bad'))));
    choosePhoto();
    type('Aqua');
    await settle();
    await save();
    expect($('.dialog__error')?.textContent).toContain("Couldn't upload that photo.");
    expect(rename).not.toHaveBeenCalled();
    expect($<HTMLButtonElement>('.dialog__btn--primary')?.textContent?.trim()).toBe('Save');
  });
});
