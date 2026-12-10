// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSuspenseQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { formatDate, formatDateTime, timeUntil, useRegionalSettings } from '../../shared/lib';
import {
  Avatar,
  Button,
  FilterTabs,
  phoneQuery,
  PlusIcon,
  useMediaQuery,
  type FilterTab,
} from '../../shared/ui';
import { invitesQuery, type ActiveInvite, type UsedInvite } from './api';
import { CreateInviteDialog } from './CreateInviteDialog';
import styles from './InvitesSection.module.css';
import { RevokeInviteDialog } from './RevokeInviteDialog';

type Tab = 'active' | 'used';

interface Person {
  id: string;
  username: string;
  displayName: string;
}

/**
 * The admin area's Invites section (requirements §6.3): active links, which can be revoked after
 * confirmation, and used links with who used them and when. Creating a link asks for the
 * password when the last confirmation is older than 15 minutes (requirements §6.4). Desktops show
 * tables, phones a card per link.
 */
export function InvitesSection() {
  const regional = useRegionalSettings();
  const invites = useSuspenseQuery(invitesQuery).data;
  const isPhone = useMediaQuery(phoneQuery);
  const [now] = useState(() => new Date());
  const [tab, setTab] = useState<Tab>('active');
  const [isCreating, setCreating] = useState(false);
  const [revoking, setRevoking] = useState<ActiveInvite>();

  const tabs: FilterTab<Tab>[] = [
    { id: 'active', label: `Active · ${String(invites.active.length)}` },
    { id: 'used', label: `Used · ${String(invites.used.length)}` },
  ];
  const createButton = (
    <Button
      className={styles.create}
      onPress={() => {
        setCreating(true);
      }}
    >
      <PlusIcon size={16} />
      Create invite link
    </Button>
  );

  return (
    <section aria-labelledby="invites-title" className={styles.section}>
      <header className={styles.header}>
        <div className={styles.heading}>
          <h2 id="invites-title" className={styles.title}>
            Invites
          </h2>
          <p className={styles.description}>
            Each invite link lets one person create an account, once. Share it privately: whoever
            has it can use it until it expires.
          </p>
        </div>
        {createButton}
      </header>

      <FilterTabs aria-label="Invite links" tabs={tabs} value={tab} onChange={setTab} />

      {tab === 'active' ? (
        invites.active.length === 0 ? (
          <div className={styles.empty}>
            <p className={styles.emptyTitle}>No active invite links</p>
            <p className={styles.emptyHint}>
              Create one to invite someone. Used links are listed under “Used”.
            </p>
            {createButton}
          </div>
        ) : isPhone ? (
          <ul className={styles.cards} aria-label="Active invite links">
            {invites.active.map((invite) => (
              <li key={invite.id} className={styles.card}>
                <div className={styles.cardTop}>
                  <PersonCell person={invite.createdBy} />
                  <RevokeButton
                    invite={invite}
                    onPress={() => {
                      setRevoking(invite);
                    }}
                  />
                </div>
                <p className={styles.cardMeta}>
                  Created {formatDate(invite.createdAt, regional)} · Expires{' '}
                  {formatDate(invite.expiresAt, regional)} ({timeUntil(invite.expiresAt, now)})
                </p>
              </li>
            ))}
          </ul>
        ) : (
          <div className={styles.tableFrame}>
            <table className={styles.table}>
              <caption className={styles.caption}>Active invite links</caption>
              <thead>
                <tr>
                  <th scope="col">Created by</th>
                  <th scope="col">Created</th>
                  <th scope="col">Expires</th>
                  <th scope="col">
                    <span className={styles.caption}>Actions</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {invites.active.map((invite) => (
                  <tr key={invite.id}>
                    <td>
                      <PersonCell person={invite.createdBy} />
                    </td>
                    <td>{formatDate(invite.createdAt, regional)}</td>
                    <td>
                      <span className={styles.primary}>
                        {formatDate(invite.expiresAt, regional)}
                      </span>
                      <span className={styles.secondary}>{timeUntil(invite.expiresAt, now)}</span>
                    </td>
                    <td className={styles.actions}>
                      <RevokeButton
                        invite={invite}
                        onPress={() => {
                          setRevoking(invite);
                        }}
                      />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )
      ) : (
        <UsedInvites invites={invites.used} isPhone={isPhone} now={now} />
      )}

      {isCreating && (
        <CreateInviteDialog
          onClose={() => {
            setCreating(false);
          }}
        />
      )}
      {revoking !== undefined && (
        <RevokeInviteDialog
          invite={revoking}
          onClose={() => {
            setRevoking(undefined);
          }}
        />
      )}
    </section>
  );
}

function UsedInvites({
  invites,
  isPhone,
  now,
}: {
  invites: readonly UsedInvite[];
  isPhone: boolean;
  now: Date;
}) {
  const regional = useRegionalSettings();
  if (invites.length === 0) {
    return (
      <div className={styles.empty}>
        <p className={styles.emptyTitle}>No used invite links</p>
        <p className={styles.emptyHint}>
          A link is listed here once someone has created an account with it.
        </p>
      </div>
    );
  }

  if (isPhone) {
    return (
      <ul className={styles.cards} aria-label="Used invite links">
        {invites.map((invite) => (
          <li key={invite.id} className={styles.card}>
            <PersonCell person={invite.usedBy} />
            <p className={styles.cardMeta}>
              Used {formatDateTime(invite.usedAt, now, regional, { year: 'always' })} · Created by{' '}
              <bdi>{invite.createdBy.displayName}</bdi> (@{invite.createdBy.username})
            </p>
          </li>
        ))}
      </ul>
    );
  }

  return (
    <div className={styles.tableFrame}>
      <table className={styles.table}>
        <caption className={styles.caption}>Used invite links</caption>
        <thead>
          <tr>
            <th scope="col">Used by</th>
            <th scope="col">Used</th>
            <th scope="col">Created by</th>
          </tr>
        </thead>
        <tbody>
          {invites.map((invite) => (
            <tr key={invite.id}>
              <td>
                <PersonCell person={invite.usedBy} />
              </td>
              <td>{formatDateTime(invite.usedAt, now, regional, { year: 'always' })}</td>
              <td>
                <bdi className={styles.primary}>{invite.createdBy.displayName}</bdi>
                <span className={styles.secondary}>@{invite.createdBy.username}</span>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

/** Display names can look alike, so the username is shown beside them in the admin area (§6.1). */
function PersonCell({ person }: { person: Person }) {
  return (
    <span className={styles.person}>
      <Avatar user={person} size="large" />
      <span className={styles.personText}>
        <bdi className={styles.primary}>{person.displayName}</bdi>
        <span className={styles.secondary}>@{person.username}</span>
      </span>
    </span>
  );
}

function RevokeButton({ invite, onPress }: { invite: ActiveInvite; onPress: () => void }) {
  const regional = useRegionalSettings();
  return (
    <Button
      variant="secondary"
      aria-label={`Revoke the link ${invite.createdBy.displayName} created on ${formatDate(invite.createdAt, regional)}`}
      onPress={onPress}
    >
      Revoke
    </Button>
  );
}
