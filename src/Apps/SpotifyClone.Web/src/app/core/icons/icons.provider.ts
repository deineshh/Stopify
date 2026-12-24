import { EnvironmentProviders, inject, provideAppInitializer } from '@angular/core';
import { FaIconLibrary } from '@fortawesome/angular-fontawesome';
import type { IconDefinition } from '@fortawesome/free-solid-svg-icons';
import { faFacebook, faGoogle, faInstagram, faTwitter } from '@fortawesome/free-brands-svg-icons';
import { faCircleLeft, faCircleRight } from '@fortawesome/free-regular-svg-icons';
import {
  faArrowDown,
  faArrowUp,
  faBackwardStep,
  faBars,
  faBell,
  faBookOpen,
  faBucket,
  faCaretDown,
  faCheck,
  faCompass,
  faThumbsUp,
  faBookmark,
  faChevronDown,
  faChevronRight,
  faChevronUp,
  faCircleCheck,
  faCircleMinus,
  faCirclePlus,
  faClock,
  faCompactDisc,
  faCompress,
  faComputer,
  faEllipsis,
  faExclamation,
  faExpand,
  faEye,
  faEyeSlash,
  faForwardStep,
  faGlobe,
  faHouse,
  faLessThan,
  faListUl,
  faLock,
  faMagnifyingGlass,
  faMicrophone,
  faMusic,
  faPause,
  faPen,
  faPlay,
  faPlus,
  faRepeat,
  faShuffle,
  faTowerBroadcast,
  faTrashCan,
  faUpload,
  faUpRightAndDownLeftFromCenter,
  faUpRightFromSquare,
  faUser,
  faUserGroup,
  faUserPlus,
  faVolumeHigh,
  faVolumeLow,
  faVolumeOff,
  faVolumeXmark,
  faXmark,
} from '@fortawesome/free-solid-svg-icons';

/**
 * Font Awesome 7's house leaves a strip of wall under the door, which reads as an underline at
 * header size. Same house, with the door open to the ground like Spotify's Home icon.
 */
const HOME_HOUSE: IconDefinition = {
  ...faHouse,
  icon: [
    faHouse.icon[0],
    faHouse.icon[1],
    faHouse.icon[2],
    faHouse.icon[3],
    'M277.8 8.6c-12.3-11.4-31.3-11.4-43.5 0l-224 208c-9.6 9-12.8 22.9-8 35.1S18.8 272 32 272l16 0 0 176c0 35.3 28.7 64 64 64l80 0 0-144c0-26.5 21.5-48 48-48l32 0c26.5 0 48 21.5 48 48l0 144 80 0c35.3 0 64-28.7 64-64l0-176 16 0c13.2 0 25-8.1 29.8-20.3s1.6-26.2-8-35.1l-224-208z',
  ],
};

/**
 * Every icon the UI uses, registered once so templates can reference them by name
 * (`<fa-icon [icon]="['fas', 'play']" />`) while the bundle only ships what is listed here.
 */
const APP_ICONS = [
  // brands
  faFacebook,
  faGoogle,
  faInstagram,
  faTwitter,
  // regular
  faCircleLeft,
  faCircleRight,
  // solid
  faArrowDown,
  faArrowUp,
  faBackwardStep,
  faBars,
  faBell,
  faBookOpen,
  faBucket,
  faCaretDown,
  faCheck,
  faCompass,
  faThumbsUp,
  faBookmark,
  faChevronDown,
  faChevronRight,
  faChevronUp,
  faCircleCheck,
  faCircleMinus,
  faCirclePlus,
  faClock,
  faCompactDisc,
  faCompress,
  faComputer,
  faEllipsis,
  faExclamation,
  faExpand,
  faEye,
  faEyeSlash,
  faForwardStep,
  faGlobe,
  HOME_HOUSE,
  faLessThan,
  faListUl,
  faLock,
  faMagnifyingGlass,
  faMicrophone,
  faMusic,
  faPause,
  faPen,
  faPlay,
  faPlus,
  faRepeat,
  faShuffle,
  faTowerBroadcast,
  faTrashCan,
  faUpload,
  faUpRightAndDownLeftFromCenter,
  faUpRightFromSquare,
  faUser,
  faUserGroup,
  faUserPlus,
  faVolumeHigh,
  faVolumeLow,
  faVolumeOff,
  faVolumeXmark,
  faXmark,
];

export function provideIcons(): EnvironmentProviders {
  return provideAppInitializer(() => {
    inject(FaIconLibrary).addIcons(...APP_ICONS);
  });
}
