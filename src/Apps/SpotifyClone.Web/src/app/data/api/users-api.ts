import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';
import { UserRole } from '../models/profile.models';
import { ImageMetadataDto } from './catalog.dtos';
import { UploadedImage, toImageLink } from './media-api';

/** What everyone can see of a user (`GET /users/{id}`). */
export interface UserProfileDto {
  id: string;
  displayName: string;
  role: UserRole;
  avatar: ImageMetadataDto | null;
}

/** The limit from the Accounts module (DisplayNameRules). */
export const DISPLAY_NAME_MAX_LENGTH = 32;

/** Typed client for public profiles and changing one's own. Who is signed in stays in `AuthApi`. */
@Injectable({ providedIn: 'root' })
export class UsersApi {
  private readonly http = inject(HttpClient);
  private readonly url = injectApiUrl();

  user(id: string): Observable<UserProfileDto> {
    return this.http.get<UserProfileDto>(this.url(`/users/${encodeURIComponent(id)}`));
  }

  rename(id: string, displayName: string): Observable<void> {
    return this.http.put<void>(this.url(`/users/${encodeURIComponent(id)}/profile`), { displayName });
  }

  /** With a shared activity, the people who follow the user see what they listen to. */
  editPrivacy(id: string, sharesListeningActivity: boolean): Observable<void> {
    return this.http.put<void>(this.url(`/users/${encodeURIComponent(id)}/privacy`), { sharesListeningActivity });
  }

  /** Makes an uploaded image the user's photo (see `MediaApi`). */
  linkAvatar(id: string, image: UploadedImage): Observable<void> {
    return this.http.put<void>(this.url(`/users/${encodeURIComponent(id)}/avatar`), toImageLink(image));
  }

  removeAvatar(id: string): Observable<void> {
    return this.http.delete<void>(this.url(`/users/${encodeURIComponent(id)}/avatar`));
  }

  /** Admins only, and not their own. */
  changeRole(id: string, role: UserRole): Observable<void> {
    return this.http.put<void>(this.url(`/admin/users/${encodeURIComponent(id)}/role`), { role });
  }
}
