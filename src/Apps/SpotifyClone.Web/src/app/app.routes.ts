import { Routes } from '@angular/router';
import { authGuard, creatorGuard, guestGuard } from '@core/auth/auth.guards';
import { skinIs } from '@core/appearance/appearance.store';

const TITLE = 'Stopify - Web Player: Music for everyone';

/** The pages shown inside the app's frame. Every skin's layout shows the same pages. */
const pages: Routes = [
  {
    path: '',
    title: TITLE,
    loadComponent: () => import('@features/home/home-page').then((m) => m.HomePage),
  },
  {
    path: 'search',
    title: 'Search - Stopify',
    loadComponent: () =>
      import('@features/search/search-browse/search-browse-page').then((m) => m.SearchBrowsePage),
  },
  {
    path: 'search/:query',
    title: 'Search - Stopify',
    loadComponent: () =>
      import('@features/search/search-results/search-results-page').then((m) => m.SearchResultsPage),
  },
  {
    path: 'playlist/:id',
    title: TITLE,
    loadComponent: () => import('@features/playlist/playlist-page').then((m) => m.PlaylistPage),
  },
  {
    path: 'album/:id',
    title: TITLE,
    loadComponent: () => import('@features/album/album-page').then((m) => m.AlbumPage),
  },
  {
    path: 'artist/:id',
    title: TITLE,
    loadComponent: () => import('@features/artist/artist-page').then((m) => m.ArtistPage),
  },
  {
    path: 'genre/:id',
    title: TITLE,
    data: { kind: 'genre' },
    loadComponent: () => import('@features/genre/genre-page').then((m) => m.GenrePage),
  },
  {
    path: 'mood/:id',
    title: TITLE,
    data: { kind: 'mood' },
    loadComponent: () => import('@features/genre/genre-page').then((m) => m.GenrePage),
  },
  {
    path: 'mix/:id',
    title: TITLE,
    canActivate: [authGuard],
    loadComponent: () => import('@features/mix/mix-page').then((m) => m.MixPage),
  },
  {
    path: 'user/:id',
    title: TITLE,
    loadComponent: () => import('@features/profile/profile-page').then((m) => m.ProfilePage),
  },
  {
    path: 'whats-new',
    title: "What's New - Stopify",
    canActivate: [authGuard],
    loadComponent: () => import('@features/whats-new/whats-new-page').then((m) => m.WhatsNewPage),
  },
  {
    path: 'friends',
    title: 'Friend Activity - Stopify',
    canActivate: [authGuard],
    loadComponent: () => import('@features/friends/friends-page').then((m) => m.FriendsPage),
  },
  {
    path: 'settings',
    title: 'Settings - Stopify',
    canActivate: [authGuard],
    loadComponent: () => import('@features/settings/settings-page').then((m) => m.SettingsPage),
  },
  {
    path: 'premium',
    title: 'Premium - Stopify',
    loadComponent: () => import('@features/premium/premium-page').then((m) => m.PremiumPage),
  },
  {
    // Stripe sends people back to these two (StripePaymentProviderService).
    path: 'premium/success',
    title: 'Premium - Stopify',
    canActivate: [authGuard],
    loadComponent: () => import('@features/premium/premium-success-page').then((m) => m.PremiumSuccessPage),
  },
  { path: 'premium/cancel', redirectTo: 'premium' },
  {
    path: 'collection',
    title: 'Your Library - Stopify',
    canActivate: [authGuard],
    loadComponent: () => import('@features/library/library-page').then((m) => m.LibraryPage),
  },
  {
    path: 'lyrics',
    title: 'Lyrics - Stopify',
    loadComponent: () => import('@features/lyrics/lyrics-page').then((m) => m.LyricsPage),
  },
  {
    path: 'uploads',
    title: 'Your uploads - Stopify',
    canActivate: [creatorGuard],
    loadComponent: () => import('@features/uploads/uploads-page').then((m) => m.UploadsPage),
  },
  {
    path: 'uploads/:id',
    title: 'Upload - Stopify',
    canActivate: [creatorGuard],
    loadComponent: () => import('@features/uploads/import-batch-page').then((m) => m.ImportBatchPage),
  },
];

export const routes: Routes = [
  // One route per skin that has its own layout (guarded by skinIs), then Stopify's, which is
  // also the fallback for any skin without one.
  {
    path: '',
    canMatch: [skinIs('youtune')],
    loadComponent: () => import('@layout/skins/youtune/youtune-layout').then((m) => m.YoutuneLayout),
    children: pages,
  },
  {
    path: '',
    canMatch: [skinIs('appel')],
    loadComponent: () => import('@layout/skins/appel/appel-layout').then((m) => m.AppelLayout),
    children: pages,
  },
  {
    path: '',
    loadComponent: () => import('@layout/main-layout/main-layout').then((m) => m.MainLayout),
    children: pages,
  },
  {
    // Full-screen form like sign up, for creators and admins.
    path: 'upload',
    title: 'Upload music - Stopify',
    canActivate: [creatorGuard],
    loadComponent: () => import('@features/upload/upload-page').then((m) => m.UploadPage),
  },
  {
    path: 'signup',
    title: 'Sign up - Stopify',
    data: { flow: 'signup' },
    canActivate: [guestGuard],
    loadComponent: () => import('@features/auth/auth-page').then((m) => m.AuthPage),
  },
  {
    path: 'login',
    title: 'Log in - Stopify',
    data: { flow: 'login' },
    canActivate: [guestGuard],
    loadComponent: () => import('@features/auth/auth-page').then((m) => m.AuthPage),
  },
  {
    // Google sign-in lands here (AuthController.LoginGoogleCallback).
    path: 'auth-success',
    title: 'Logging in - Stopify',
    loadComponent: () => import('@features/auth/auth-callback-page').then((m) => m.AuthCallbackPage),
  },
  { path: '**', redirectTo: '' },
];
