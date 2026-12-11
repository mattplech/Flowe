// SPDX-License-Identifier: AGPL-3.0-or-later

import { useQuery } from '@tanstack/react-query';
import { Link, useNavigate } from '@tanstack/react-router';
import clsx from 'clsx';
import { useCallback, useEffect, useId, useRef, useState, type RefObject } from 'react';
import { Button } from 'react-aria-components';
import {
  accentClass,
  Button as UiButton,
  IconToggleButton,
  PlusIcon,
  ProjectIcon,
  SearchField,
  StarIcon,
} from '../../shared/ui';
import { projectsQuery, useSetFavorite } from './api';
import {
  ownInvitationsQuery,
  roleLabels,
  useAcceptInvitation,
  useDeclineInvitation,
  type OwnInvitation,
} from './membersApi';
import { CreateProjectDialog } from './CreateProjectDialog';
import { toProjectSummary, type ProjectSummary } from './model';
import styles from './NavigationMenu.module.css';
import { listMenuInvitations, listMenuProjects } from './projectList';

export interface NavigationMenuProps {
  /** The panel's ID, which the menu button names in `aria-controls`. */
  id: string;
  isOpen: boolean;
  onClose: () => void;
  /** The header's menu button, which opens and closes the panel itself. */
  menuButtonRef: RefObject<HTMLElement | null>;
}

/**
 * The navigation menu (requirements §13.2): a panel that slides in from the left below the header,
 * fills the window's height and dims the page beside it. It has the "Filter projects" field, the
 * projects the user is a member of, favorites first and each group by name, with the one open on
 * the board marked, and "New project" fixed at its bottom.
 *
 * The page beside it is the app shell's to make inert; the header stays usable, so its menu button
 * closes the panel again. Escape, a click outside the panel and choosing a project close it too,
 * and focus returns to the menu button when it was in the panel.
 *
 * Pending project invitations come first, with Accept and Decline (requirements §7.4); an accepted
 * project joins the list below at once. Each project's star marks it as a favorite; the list
 * keeps its order until the menu opens again, so a starred project doesn't jump away from the
 * pointer. "My tasks" arrives with step 10 (§13.4); until then it is hidden.
 */
export function NavigationMenu({ id, isOpen, onClose, menuButtonRef }: NavigationMenuProps) {
  const panelRef = useRef<HTMLElement>(null);
  const [text, setText] = useState('');
  const [creating, setCreating] = useState(false);
  const navigate = useNavigate();

  // Each time the panel opens, it starts with an empty filter and every project.
  const [wasOpen, setWasOpen] = useState(isOpen);
  if (wasOpen !== isOpen) {
    setWasOpen(isOpen);
    if (isOpen) {
      setText('');
    }
  }

  const close = useCallback(() => {
    // Focus that was in the panel would be lost while it hides; it goes back to the menu button.
    const focused = document.activeElement;
    if (focused === document.body || (panelRef.current?.contains(focused) ?? false)) {
      menuButtonRef.current?.focus();
    }
    onClose();
  }, [onClose, menuButtonRef]);

  useEffect(() => {
    if (isOpen) {
      panelRef.current?.focus();
    }
  }, [isOpen]);

  useEffect(() => {
    if (!isOpen) {
      return;
    }
    const onKeyDown = (event: KeyboardEvent) => {
      // The filter field keeps an Escape that clears its text; the next one closes the panel.
      if (event.key === 'Escape' && !event.defaultPrevented) {
        close();
      }
    };
    const onClick = (event: MouseEvent) => {
      const target = event.target as Node;
      const inPanel = panelRef.current?.contains(target) ?? true;
      if (!inPanel && !(menuButtonRef.current?.contains(target) ?? false)) {
        close();
      }
    };
    document.addEventListener('keydown', onKeyDown);
    document.addEventListener('click', onClick);
    return () => {
      document.removeEventListener('keydown', onKeyDown);
      document.removeEventListener('click', onClick);
    };
  }, [isOpen, close, menuButtonRef]);

  return (
    <>
      <div className={styles.scrim} data-open={isOpen || undefined} />
      <nav
        id={id}
        ref={panelRef}
        aria-label="Navigation menu"
        tabIndex={-1}
        className={styles.panel}
        data-open={isOpen || undefined}
      >
        <div className={styles.filter}>
          <SearchField
            aria-label="Filter projects"
            placeholder="Filter projects"
            value={text}
            onChange={setText}
          />
        </div>
        <div className={styles.scrollArea}>
          <MenuInvitations text={text} />
          <MenuProjects text={text} isOpen={isOpen} onChoose={close} />
        </div>
        <div className={styles.footer}>
          <Button
            className={clsx(styles.action)}
            onPress={() => {
              close();
              setCreating(true);
            }}
          >
            <PlusIcon size={16} aria-hidden />
            New project
          </Button>
        </div>
      </nav>
      <CreateProjectDialog
        isOpen={creating}
        onClose={() => {
          setCreating(false);
        }}
        onCreated={(project) => {
          setCreating(false);
          void navigate({ to: '/p/$key', params: { key: project.key } });
        }}
      />
    </>
  );
}

/** The "Invitations" group, hidden while there are none or none match the filter. */
function MenuInvitations({ text }: { text: string }) {
  const headingId = useId();
  const invitations = listMenuInvitations(useQuery(ownInvitationsQuery).data ?? [], text);
  if (invitations.length === 0) {
    return null;
  }
  return (
    <section aria-labelledby={headingId} className={styles.group}>
      <div className={styles.heading}>
        <h2 id={headingId} className={styles.headingText}>
          Invitations
        </h2>
        <span className={styles.count}>{invitations.length}</span>
      </div>
      <ul className={styles.list}>
        {invitations.map((invitation) => (
          <MenuInvitationRow key={invitation.id} invitation={invitation} />
        ))}
      </ul>
    </section>
  );
}

/** An invitation: the project, who invited the user with which role, and Decline and Accept. */
function MenuInvitationRow({ invitation }: { invitation: OwnInvitation }) {
  const accept = useAcceptInvitation();
  const decline = useDeclineInvitation();
  const { project } = invitation;
  const isPending = accept.isPending || decline.isPending;
  return (
    <li className={clsx(styles.invitation)}>
      <span className={clsx(styles.icon, accentClass(project.color))}>
        <ProjectIcon size={18} aria-hidden />
      </span>
      <span className={clsx(styles.invitationText)}>
        <bdi className={styles.name}>{project.name}</bdi>
        <span className={styles.invitedBy}>
          <bdi>{invitation.invitedBy.displayName}</bdi> · {roleLabels[invitation.role]}
        </span>
      </span>
      <span className={clsx(styles.invitationButtons)}>
        <UiButton
          variant="secondary"
          className={styles.small}
          isDisabled={isPending}
          aria-label={`Decline ${project.name}`}
          onPress={() => {
            decline.mutate(invitation.id);
          }}
        >
          Decline
        </UiButton>
        <UiButton
          className={styles.small}
          isDisabled={isPending}
          aria-label={`Accept ${project.name}`}
          onPress={() => {
            accept.mutate(invitation.id);
          }}
        >
          Accept
        </UiButton>
      </span>
    </li>
  );
}

/** The "Projects" group: its heading with the number shown, and the projects or why there are none. */
function MenuProjects({
  text,
  isOpen,
  onChoose,
}: {
  text: string;
  isOpen: boolean;
  onChoose: () => void;
}) {
  const headingId = useId();
  const query = useQuery(projectsQuery);
  const setFavorite = useSetFavorite();

  // The favorites as the menu opened, or as they loaded after: starring a project doesn't move
  // it from under the pointer. The next opening sorts it among the favorites.
  const [opened, setOpened] = useState<{
    isOpen: boolean;
    favorites: ReadonlyMap<string, boolean> | undefined;
  }>({ isOpen: false, favorites: undefined });
  if (opened.isOpen !== isOpen || (opened.favorites === undefined && query.data !== undefined)) {
    setOpened({
      isOpen,
      favorites:
        query.data === undefined
          ? undefined
          : new Map(query.data.map((project) => [project.id, project.favorite])),
    });
  }
  const projects =
    query.data === undefined
      ? undefined
      : listMenuProjects(query.data.map(toProjectSummary), text, opened.favorites ?? new Map());

  return (
    <section aria-labelledby={headingId} className={styles.group}>
      <div className={styles.heading}>
        <h2 id={headingId} className={styles.headingText}>
          Projects
        </h2>
        {projects !== undefined && projects.length > 0 && (
          <span className={styles.count}>{projects.length}</span>
        )}
      </div>
      {query.isError && projects === undefined ? (
        <p className={styles.empty}>Your projects couldn’t be loaded. Try again later.</p>
      ) : projects === undefined ? null : projects.length > 0 ? (
        <ul className={styles.list}>
          {projects.map((project) => (
            <MenuProjectRow
              key={project.id}
              project={project}
              onChoose={onChoose}
              onFavoriteChange={(favorite) => {
                setFavorite(project.key, favorite);
              }}
            />
          ))}
        </ul>
      ) : text.trim() === '' && query.data?.length === 0 ? (
        <p className={styles.empty}>
          You aren’t a member of any project yet. Create one, or accept an invitation when someone
          sends you one.
        </p>
      ) : (
        <p className={styles.empty}>
          No projects or invitations match “<bdi>{text.trim()}</bdi>”.
        </p>
      )}
    </section>
  );
}

/**
 * A project of the menu: its icon, name and key, leading to its board, and the favorite star. The
 * project open on the board is the link's current page.
 */
function MenuProjectRow({
  project,
  onChoose,
  onFavoriteChange,
}: {
  project: ProjectSummary;
  onChoose: () => void;
  onFavoriteChange: (favorite: boolean) => void;
}) {
  return (
    <li className={styles.row}>
      <span className={clsx(styles.icon, accentClass(project.color))}>
        <ProjectIcon size={18} aria-hidden />
      </span>
      <Link to="/p/$key" params={{ key: project.key }} className={styles.link} onClick={onChoose}>
        <bdi className={styles.name}>{project.name}</bdi>{' '}
        <span className={styles.key}>{project.key}</span>
      </Link>
      {/* Favorites arrive with the full board (step 5); until then the star is disabled. */}
      <IconToggleButton
        aria-label={`Favorite ${project.name}`}
        isSelected={project.favorite}
        onChange={onFavoriteChange}
        className={styles.star}
      >
        <StarIcon size={18} fill={project.favorite ? 'currentColor' : 'none'} />
      </IconToggleButton>
    </li>
  );
}
