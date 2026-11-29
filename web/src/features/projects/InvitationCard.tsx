// SPDX-License-Identifier: AGPL-3.0-or-later

import { Button, TagList } from '../../shared/ui';
import styles from './cards.module.css';
import type { ProjectInvitationSummary } from './model';
import { ProjectIdentity } from './ProjectIdentity';

/**
 * A pending project invitation (requirements §7.4): the project, who invited the user and with
 * which role, and the buttons to decline or accept it.
 */
export function InvitationCard({
  invitation,
  onAccept,
  onDecline,
}: {
  invitation: ProjectInvitationSummary;
  onAccept: () => void;
  onDecline: () => void;
}) {
  const { project } = invitation;
  return (
    <article className={styles.card}>
      <ProjectIdentity
        name={project.name}
        color={project.color}
        meta={
          <>
            <bdi>{invitation.invitedBy.displayName}</bdi> invited you · {invitation.role}
          </>
        }
      />
      <TagList tags={project.tags} />
      <div className={styles.buttons}>
        <Button
          variant="secondary"
          className={styles.button}
          onPress={onDecline}
          aria-label={`Decline ${project.name}`}
        >
          Decline
        </Button>
        <Button className={styles.button} onPress={onAccept} aria-label={`Accept ${project.name}`}>
          Accept
        </Button>
      </div>
    </article>
  );
}
