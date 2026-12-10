// SPDX-License-Identifier: AGPL-3.0-or-later

import 'react-easy-crop/react-easy-crop.css';
import clsx from 'clsx';
import { useState } from 'react';
import Cropper, { type Area, type MediaSize } from 'react-easy-crop';
import { Label, Slider, SliderThumb, SliderTrack } from 'react-aria-components';
import { Button, Dialog, DialogButtons, DialogStatus } from '../../shared/ui';
import type { AvatarCrop } from './api';
import styles from './AvatarCropDialog.module.css';

const maxZoom = 4;

/**
 * "Crop your avatar" (requirements §6.1): the chosen image under a round window, dragged into place
 * and zoomed with the slider, or with the arrow keys and the mouse wheel. Saving sends the original
 * image and the square shown, in the image's own pixels; the server cuts it out (ADR 0019).
 */
export function AvatarCropDialog({
  imageUrl,
  isSaving,
  error,
  onSave,
  onClose,
}: {
  /** The chosen file's object URL, which the caller creates and releases. */
  imageUrl: string;
  isSaving: boolean;
  /** Why the server refused the image, shown in the dialog's footer. */
  error: string | undefined;
  onSave: (crop: AvatarCrop) => void;
  onClose: () => void;
}) {
  const [position, setPosition] = useState({ x: 0, y: 0 });
  const [zoom, setZoom] = useState(1);
  const [area, setArea] = useState<Area>();
  const [media, setMedia] = useState<MediaSize>();

  const save = () => {
    if (area !== undefined && media !== undefined) {
      onSave(squareWithin(area, media.naturalWidth, media.naturalHeight));
    }
  };

  return (
    <Dialog
      title="Crop your avatar"
      isOpen
      onClose={onClose}
      isKeyboardDismissDisabled={isSaving}
      className={styles.dialog}
      footer={
        <>
          <DialogStatus>
            {error !== undefined && (
              <span className={styles.error} role="alert">
                {error}
              </span>
            )}
          </DialogStatus>
          <DialogButtons>
            <Button variant="secondary" onPress={onClose} isDisabled={isSaving}>
              Cancel
            </Button>
            <Button onPress={save} isPending={isSaving} isDisabled={area === undefined}>
              Save avatar
            </Button>
          </DialogButtons>
        </>
      }
    >
      <p className={styles.hint}>Drag the image to position it, and zoom to fit.</p>
      <div className={styles.cropArea}>
        <Cropper
          image={imageUrl}
          crop={position}
          zoom={zoom}
          maxZoom={maxZoom}
          aspect={1}
          cropShape="round"
          showGrid={false}
          disableAutomaticStylesInjection
          onCropChange={setPosition}
          onZoomChange={setZoom}
          onCropComplete={(_, pixels) => {
            setArea(pixels);
          }}
          onMediaLoaded={setMedia}
        />
      </div>
      <Slider
        className={clsx(styles.zoom)}
        minValue={1}
        maxValue={maxZoom}
        step={0.01}
        value={zoom}
        onChange={setZoom}
      >
        <Label className={clsx(styles.zoomLabel)}>Zoom</Label>
        <SliderTrack className={clsx(styles.track)}>
          {({ state }) => (
            <>
              <div
                className={styles.fill}
                style={{ width: `${String(state.getThumbPercent(0) * 100)}%` }}
              />
              <SliderThumb className={clsx(styles.thumb)} />
            </>
          )}
        </SliderTrack>
      </Slider>
    </Dialog>
  );
}

/**
 * The square to send: the crop area rounded to whole pixels, made square and kept inside the image,
 * which rounding could otherwise leave by a pixel.
 */
export function squareWithin(area: Area, width: number, height: number): AvatarCrop {
  const size = Math.max(1, Math.min(Math.round(Math.min(area.width, area.height)), width, height));
  return {
    x: Math.min(Math.max(0, Math.round(area.x)), width - size),
    y: Math.min(Math.max(0, Math.round(area.y)), height - size),
    size,
  };
}
