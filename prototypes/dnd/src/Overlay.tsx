// SPDX-License-Identifier: AGPL-3.0-or-later

import { motion, useSpring } from 'motion/react';
import { useBoard } from './boardStore.ts';
import { CardBody, CardHandle } from './Card.tsx';
import { overlayOpacity, overlayTilt, overlayX, overlayY, useUi } from './dragStore.ts';
import { config } from './settings.ts';

// The dragged card, held by its top edge (§8.5). The pointer's horizontal speed becomes a tilt
// around the top centre (or the grab point), capped at ±10° (dragController.ts): moving right, the
// bottom trails to the left. A spring follows it, so the card swings while the pointer moves and
// settles upright when it stops.

export function Overlay() {
  const overlay = useUi((state) => state.overlay);
  const task = useBoard((state) => (overlay ? state.tasks[overlay.taskId] : undefined));
  const rotate = useSpring(overlayTilt, { stiffness: 260, damping: 18, mass: 0.6 });

  if (!overlay || !task) return null;
  return (
    <motion.div
      className="overlay"
      aria-hidden
      style={{
        x: overlayX,
        y: overlayY,
        rotate: config.reducedMotion ? 0 : rotate,
        opacity: overlayOpacity,
        width: overlay.width,
        transformOrigin: `${String(overlay.pivotX)}px ${String(overlay.pivotY)}px`,
      }}
    >
      <div className="card card-dragging">
        <div className="card-handle">
          <CardHandle task={task} done={overlay.done} />
        </div>
        <CardBody task={task} done={overlay.done} />
      </div>
    </motion.div>
  );
}
