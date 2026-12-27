// Browser helpers of Klyroo.Dashboard.

/** Saves `text` as a file named `fileName`, as the browser's download does. */
export function downloadText(fileName, text, mimeType) {
  const url = URL.createObjectURL(new Blob([text], { type: mimeType }));
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.style.display = 'none';
  document.body.appendChild(link);
  link.click();
  link.remove();
  // Revoke after the click has been handled, or some browsers cancel the download.
  setTimeout(() => URL.revokeObjectURL(url), 0);
}

// --- A grid whose blocks the user moves and resizes (KlyDashboardGrid with a Layout) -----------------------------------------------------
// The layout itself lives in .NET: this module only turns a pointer into cells, reports the width of the grid for its breakpoints, and stops
// the arrow keys from scrolling the page while a block is picked up. Everything is undone by detachGrid.

const grids = new WeakMap();

/** The geometry of a grid: its box, its columns, the height of a row, the gaps, and whether columns run from the right. */
export function gridMetrics(element) {
  const style = getComputedStyle(element);
  const box = element.getBoundingClientRect();
  const columns = Math.max(1, Number(element.getAttribute('data-columns')) || 1);
  const rowHeight = Math.max(1, Number(element.getAttribute('data-row-height')) || 80);
  const columnGap = parseFloat(style.columnGap) || 0;
  const rowGap = parseFloat(style.rowGap) || 0;
  return { box, columns, rowHeight, columnGap, rowGap, rtl: style.direction === 'rtl' };
}

/** The distance of a point from the start edge of the grid (the left, or the right in a right-to-left page) and from its top. */
export function localPoint(metrics, clientX, clientY) {
  const { box, rtl } = metrics;
  return { x: rtl ? box.right - clientX : clientX - box.left, y: clientY - box.top };
}

/** The width of a column plus its gap, and the height of a row plus its gap. */
export function pitch(metrics) {
  const { box, columns, columnGap, rowHeight, rowGap } = metrics;
  const column = (box.width - columnGap * (columns - 1)) / columns;
  return { x: column + columnGap, y: rowHeight + rowGap };
}

/**
 * The first cell of a block whose corner is at `start` (the local point of its start-top corner) when the pointer, grabbed at `offset` from that
 * corner, is at `local`: rounded to the nearest cell, kept inside the columns for a block `width` columns wide.
 */
export function cellAt(metrics, local, offset, width) {
  const step = pitch(metrics);
  const x = Math.round((local.x - offset.x) / step.x);
  const y = Math.round((local.y - offset.y) / step.y);
  return { x: Math.min(Math.max(0, x), Math.max(0, metrics.columns - width)), y: Math.max(0, y) };
}

/** The size of a block whose start-top corner is at `corner` when its end-bottom corner follows the pointer at `local`: at least one cell, within the columns. */
export function sizeAt(metrics, local, corner, column) {
  const step = pitch(metrics);
  const w = Math.round((local.x - corner.x + metrics.columnGap) / step.x);
  const h = Math.round((local.y - corner.y + metrics.rowGap) / step.y);
  return { w: Math.min(Math.max(1, w), Math.max(1, metrics.columns - column)), h: Math.max(1, h) };
}

/** Whether a key moves or resizes a picked-up block, so the page must not scroll with it. */
export function isLayoutKey(key) {
  return key === 'ArrowLeft' || key === 'ArrowRight' || key === 'ArrowUp' || key === 'ArrowDown';
}

/** Lets the grid be moved and resized with a pointer and reports its width. `dotnet` is the DotNetObjectReference of the KlyDashboardGrid. */
export function attachGrid(element, dotnet) {
  if (!element || grids.has(element)) return;
  let drag = null;
  // The calls to .NET run one after the other, so a fast pointer cannot reorder the steps.
  let queue = Promise.resolve();
  const call = (method, ...args) => {
    queue = queue.then(() => dotnet.invokeMethodAsync(method, ...args)).catch(() => {});
    return queue;
  };

  const onPointerDown = (event) => {
    if (event.button !== 0 || !element.hasAttribute('data-editable')) return;
    const handle = event.target.closest?.('[data-grid-drag],[data-grid-resize]');
    const item = handle?.closest('[data-grid-item]');
    if (!item || !element.contains(item)) return;
    const metrics = gridMetrics(element);
    const box = item.getBoundingClientRect();
    const corner = localPoint(metrics, metrics.rtl ? box.right : box.left, box.top);
    const local = localPoint(metrics, event.clientX, event.clientY);
    drag = {
      id: item.getAttribute('data-grid-item'),
      resize: handle.hasAttribute('data-grid-resize'),
      pointer: event.pointerId,
      handle,
      corner,
      offset: { x: local.x - corner.x, y: local.y - corner.y },
      column: Number(item.getAttribute('data-x')) || 0,
      width: Number(item.getAttribute('data-w')) || 1,
      last: null,
      moved: false,
      startX: event.clientX,
      startY: event.clientY,
    };
    capture(handle, event.pointerId);
    if (drag.resize) event.preventDefault();
  };
  const release = (done, pointerId) => {
    for (const holder of [done.handle, element]) {
      try {
        holder.releasePointerCapture?.(pointerId);
      } catch {
        // The pointer is gone already (a touch that ended): nothing holds it.
      }
    }
  };

  const onPointerMove = (event) => {
    if (!drag || event.pointerId !== drag.pointer) return;
    if (!drag.moved && Math.hypot(event.clientX - drag.startX, event.clientY - drag.startY) < 4) return;
    if (!drag.moved) {
      // The blocks are in the page in the order of the layout, so the dragged one moves in the page as it crosses another, and a moved element
      // loses the pointer: the grid, which never moves, holds it until the drop. Until then the handle holds it, so a press without a move stays a click on it.
      drag.moved = true;
      capture(element, drag.pointer);
    }
    const metrics = gridMetrics(element);
    const local = localPoint(metrics, event.clientX, event.clientY);
    const next = drag.resize ? sizeAt(metrics, local, drag.corner, drag.column) : cellAt(metrics, local, drag.offset, drag.width);
    const key = drag.resize ? `${next.w}x${next.h}` : `${next.x},${next.y}`;
    if (key === drag.last) return;
    drag.last = key;
    if (drag.resize) call('ResizeTo', drag.id, next.w, next.h);
    else call('DragTo', drag.id, next.x, next.y);
  };

  const finish = (event, method) => {
    if (!drag || event.pointerId !== drag.pointer) return;
    const done = drag;
    drag = null;
    release(done, event.pointerId);
    if (!done.moved) return;
    // The click that ends a drag must not also pick the block up.
    element.addEventListener('click', swallow, { capture: true, once: true });
    setTimeout(() => element.removeEventListener('click', swallow, { capture: true }), 0);
    call(method, done.id);
  };
  const onPointerUp = (event) => finish(event, 'EndDrag');
  const onPointerCancel = (event) => finish(event, 'CancelDrag');

  const onKeyDown = (event) => {
    if (drag && event.key === 'Escape') {
      const done = drag;
      drag = null;
      release(done, done.pointer);
      if (done.moved) call('CancelDrag', done.id);
      return;
    }
    // A picked-up block moves with the arrow keys: they must not scroll the page too.
    if (isLayoutKey(event.key) && event.target.closest?.('[data-grid-item][data-grabbed]')) event.preventDefault();
  };

  let width = 0;
  const observer = typeof ResizeObserver === 'function'
    ? new ResizeObserver((entries) => {
      const next = Math.round(entries[entries.length - 1].contentRect.width);
      if (next > 0 && next !== width) {
        width = next;
        call('SetWidth', next);
      }
    })
    : null;
  observer?.observe(element);

  element.addEventListener('pointerdown', onPointerDown);
  element.addEventListener('pointermove', onPointerMove);
  element.addEventListener('pointerup', onPointerUp);
  element.addEventListener('pointercancel', onPointerCancel);
  element.addEventListener('keydown', onKeyDown);
  grids.set(element, () => {
    observer?.disconnect();
    element.removeEventListener('pointerdown', onPointerDown);
    element.removeEventListener('pointermove', onPointerMove);
    element.removeEventListener('pointerup', onPointerUp);
    element.removeEventListener('pointercancel', onPointerCancel);
    element.removeEventListener('keydown', onKeyDown);
    element.removeEventListener('click', swallow, { capture: true });
    drag = null;
  });
}

/** Removes everything attachGrid added to the element. */
export function detachGrid(element) {
  const detach = element && grids.get(element);
  if (!detach) return;
  grids.delete(element);
  detach();
}

function capture(holder, pointerId) {
  try {
    holder.setPointerCapture?.(pointerId);
  } catch {
    // The pointer is no longer active: the drag goes on with the events the grid still gets.
  }
}

function swallow(event) {
  event.stopPropagation();
  event.preventDefault();
}
