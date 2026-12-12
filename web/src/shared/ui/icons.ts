// SPDX-License-Identifier: AGPL-3.0-or-later

/**
 * The outline icons of the design, from Lucide (https://lucide.dev), under the names the app uses.
 * Lucide hides an icon from screen readers unless it is given a label: the control an icon sits
 * in carries the accessible name. A filled icon, such as the star of a favorite, sets `fill` to
 * `currentColor`.
 */
export {
  ArrowLeft as ArrowLeftIcon,
  ArrowRight as ArrowRightIcon,
  ArrowUpDown as SortIcon,
  Calendar as CalendarIcon,
  Check as CheckIcon,
  CircleAlert as AlertIcon,
  CircleCheck as CircleCheckIcon,
  Code as CodeIcon,
  Link as LinkIcon,
  List as BulletedListIcon,
  LogOut as LeaveIcon,
  ListChecks as ChecklistIcon,
  ListFilter as FilterIcon,
  ListOrdered as NumberedListIcon,
  Lock as LockIcon,
  X as CloseIcon,
  ChevronDown as ChevronDownIcon,
  ChevronLeft as ChevronLeftIcon,
  ChevronRight as ChevronRightIcon,
  ChevronsLeft as ExpandIcon,
  ChevronsRight as CollapseIcon,
  Clock as ClockIcon,
  Ellipsis as MoreIcon,
  Eye as ShowIcon,
  EyeOff as HideIcon,
  GripVertical as GripIcon,
  History as ActivityIcon,
  Inbox as InboxIcon,
  Info as InfoIcon,
  Menu as MenuIcon,
  Palette as PaletteIcon,
  Pencil as PencilIcon,
  Plus as PlusIcon,
  RotateCcw as RestoreIcon,
  Search as SearchIcon,
  Settings as SettingsIcon,
  Star as StarIcon,
  Tag as TagIcon,
  Tags as TagsIcon,
  Trash2 as TrashIcon,
  UserPlus as InviteIcon,
  UserRound as UserIcon,
  type LucideProps as IconProps,
} from 'lucide-react';

/** The placeholder project icon of the design, until projects get icons of their own. */
export { SquareKanban as ProjectIcon } from 'lucide-react';
