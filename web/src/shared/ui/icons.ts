// SPDX-License-Identifier: AGPL-3.0-or-later

/**
 * The outline icons of the design, from Lucide (https://lucide.dev), under the names the app uses.
 * Lucide hides an icon from screen readers unless it is given a label: the control an icon sits
 * in carries the accessible name. A filled icon, such as the star of a favorite, sets `fill` to
 * `currentColor`.
 */
export {
  ArrowUpDown as SortIcon,
  Check as CheckIcon,
  CircleAlert as AlertIcon,
  CircleCheck as CircleCheckIcon,
  Code as CodeIcon,
  Link as LinkIcon,
  List as BulletedListIcon,
  ListChecks as ChecklistIcon,
  ListOrdered as NumberedListIcon,
  X as CloseIcon,
  ChevronDown as ChevronDownIcon,
  ChevronLeft as ChevronLeftIcon,
  ChevronRight as ChevronRightIcon,
  Clock as ClockIcon,
  Ellipsis as MoreIcon,
  Eye as ShowIcon,
  EyeOff as HideIcon,
  Inbox as InboxIcon,
  Menu as MenuIcon,
  Plus as PlusIcon,
  Search as SearchIcon,
  Star as StarIcon,
  type LucideProps as IconProps,
} from 'lucide-react';

/** The placeholder project icon of the design, until projects get icons of their own. */
export { SquareKanban as ProjectIcon } from 'lucide-react';
