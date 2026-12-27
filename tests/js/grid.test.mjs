// The pointer and size helpers of the editable KlyDashboardGrid: node --test tests/js/*.test.mjs
import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { attachGrid, detachGrid, cellAt, sizeAt, pitch, localPoint, isLayoutKey } from '../../src/Klyroo.Dashboard/wwwroot/klyroo-dashboard.js';

// A grid 1200 pixels wide at (100, 50), 12 columns with gaps of 16 and rows of 80 with gaps of 16.
const box = { left: 100, top: 50, right: 1300, bottom: 650, width: 1200, height: 600 };
const metrics = (rtl = false) => ({ box, columns: 12, rowHeight: 80, columnGap: 16, rowGap: 16, rtl });

let direction = 'ltr';
let observers = [];
globalThis.getComputedStyle = () => ({ direction, columnGap: '16px', rowGap: '16px' });
globalThis.ResizeObserver = class {
  constructor(callback) {
    this.callback = callback;
    this.observed = [];
    this.disconnected = false;
    observers.push(this);
  }
  observe(element) { this.observed.push(element); }
  disconnect() { this.disconnected = true; }
};

class FakeElement {
  constructor(attrs = {}, rect = box) {
    this.attrs = { ...attrs };
    this.rect = rect;
    this.parent = null;
    this.listeners = new Map();
    this.captured = null;
  }
  hasAttribute(name) { return name in this.attrs; }
  getAttribute(name) { return name in this.attrs ? String(this.attrs[name]) : null; }
  getBoundingClientRect() { return this.rect; }
  contains(node) { for (let n = node; n; n = n.parent) if (n === this) return true; return false; }
  closest(selector) {
    const alternatives = selector.split(',').map((s) => s.trim());
    for (let n = this; n; n = n.parent) {
      if (alternatives.some((s) => n.matchesSimple(s))) return n;
    }
    return null;
  }
  matchesSimple(selector) {
    // [a] or [a][b]
    return [...selector.matchAll(/\[([^\]]+)\]/g)].every((m) => m[1] in this.attrs);
  }
  addEventListener(type, fn, options) {
    const key = `${type}:${options?.capture === true}`;
    if (!this.listeners.has(key)) this.listeners.set(key, new Set());
    this.listeners.get(key).add(fn);
  }
  removeEventListener(type, fn, options) {
    this.listeners.get(`${type}:${options?.capture === true}`)?.delete(fn);
  }
  count() { return [...this.listeners.values()].reduce((n, set) => n + set.size, 0); }
  dispatch(type, event) {
    for (const fn of [...(this.listeners.get(`${type}:false`) ?? [])]) fn(event);
  }
  setPointerCapture(id) { this.captured = id; }
  releasePointerCapture() { this.captured = null; }
}

function dotnet() {
  const calls = [];
  return { calls, invokeMethodAsync: (method, ...args) => { calls.push([method, ...args]); return Promise.resolve(); } };
}

const settle = () => new Promise((resolve) => setTimeout(resolve, 0));

function grid() {
  const element = new FakeElement({ 'data-columns': 12, 'data-row-height': 80, 'data-editable': '' });
  // A block of 4 columns by 3 rows at column 2, row 1.
  const step = pitch(metrics());
  const left = box.left + 2 * step.x;
  const top = box.top + step.y;
  const item = new FakeElement({ 'data-grid-item': 'sales', 'data-x': 2, 'data-w': 4 }, { left, top, right: left + 4 * step.x - 16, bottom: top + 3 * step.y - 16 });
  const handle = new FakeElement({ 'data-grid-drag': '' });
  const corner = new FakeElement({ 'data-grid-resize': '' });
  item.parent = element;
  handle.parent = item;
  corner.parent = item;
  return { element, item, handle, corner };
}

const pointer = (target, x, y, extra = {}) => ({ target, clientX: x, clientY: y, pointerId: 7, button: 0, preventDefault() { this.prevented = true; }, ...extra });

beforeEach(() => {
  direction = 'ltr';
  observers = [];
});

test('a column and its gap, and a row and its gap, make the pitch of the cells', () => {
  assert.deepEqual(pitch(metrics()), { x: (1200 - 16 * 11) / 12 + 16, y: 96 });
});

test('a point is measured from the start edge, the right one in a right-to-left page', () => {
  assert.deepEqual(localPoint(metrics(), 150, 70), { x: 50, y: 20 });
  assert.deepEqual(localPoint(metrics(true), 1250, 70), { x: 50, y: 20 });
});

test('the cell under a dragged block is the nearest one, kept inside the columns', () => {
  const m = metrics();
  const step = pitch(m);
  assert.deepEqual(cellAt(m, { x: 3 * step.x + 10, y: 2 * 96 + 5 }, { x: 10, y: 5 }, 4), { x: 3, y: 2 });
  assert.deepEqual(cellAt(m, { x: 3 * step.x + 70, y: 40 }, { x: 0, y: 0 }, 4), { x: 4, y: 0 });
  assert.deepEqual(cellAt(m, { x: -500, y: -500 }, { x: 0, y: 0 }, 4), { x: 0, y: 0 });
  assert.deepEqual(cellAt(m, { x: 5000, y: 0 }, { x: 0, y: 0 }, 4), { x: 8, y: 0 });
});

test('the size under a resized corner is at least one cell and stays inside the columns', () => {
  const m = metrics();
  const step = pitch(m);
  assert.deepEqual(sizeAt(m, { x: 2 * step.x + 3 * step.x - 16, y: 96 * 2 - 16 }, { x: 2 * step.x, y: 0 }, 2), { w: 3, h: 2 });
  assert.deepEqual(sizeAt(m, { x: 0, y: 0 }, { x: 2 * step.x, y: 96 }, 2), { w: 1, h: 1 });
  assert.deepEqual(sizeAt(m, { x: 9999, y: 300 }, { x: 2 * step.x, y: 0 }, 2), { w: 10, h: 3 });
});

test('only the arrow keys are kept from scrolling the page', () => {
  assert.equal(isLayoutKey('ArrowLeft'), true);
  assert.equal(isLayoutKey('ArrowDown'), true);
  assert.equal(isLayoutKey('Enter'), false);
  assert.equal(isLayoutKey('Tab'), false);
});

test('attaching listens to the pointer, the keys and the width, and detaching removes all of it', async () => {
  const { element } = grid();
  const net = dotnet();
  attachGrid(element, net);
  attachGrid(element, net);
  assert.equal(element.count(), 5);
  assert.equal(observers.length, 1);
  assert.deepEqual(observers[0].observed, [element]);

  observers[0].callback([{ contentRect: { width: 512.4 } }]);
  observers[0].callback([{ contentRect: { width: 512 } }]);
  await settle();
  assert.deepEqual(net.calls, [['SetWidth', 512]]);

  detachGrid(element);
  assert.equal(element.count(), 0);
  assert.equal(observers[0].disconnected, true);
  detachGrid(element);
});

test('dragging the handle reports each new cell once, then the drop, and swallows the click that ends it', async () => {
  const { element, handle, item } = grid();
  const net = dotnet();
  attachGrid(element, net);
  const step = pitch(metrics());
  const x = item.rect.left + 10;
  const y = item.rect.top + 10;

  // Grabbed 10 pixels into the block; a move of a pixel is not a drag yet.
  element.dispatch('pointerdown', pointer(handle, x, y));
  assert.equal(handle.captured, 7);
  element.dispatch('pointermove', pointer(handle, x + 1, y + 1));
  assert.equal(element.captured, null);
  element.dispatch('pointermove', pointer(handle, x + step.x, y + step.y));
  // Once it is a drag, the grid holds the pointer: the block moves in the page as it crosses another, and a moved element loses it.
  assert.equal(element.captured, 7);
  element.dispatch('pointermove', pointer(handle, x + step.x + 3, y + step.y + 2));
  element.dispatch('pointerup', pointer(handle, x + step.x, y + step.y));
  await settle();

  assert.deepEqual(net.calls, [['DragTo', 'sales', 3, 2], ['EndDrag', 'sales']]);
  assert.equal(handle.captured, null);
  assert.equal(element.captured, null);
  detachGrid(element);
});

test('a pointer that is no longer active ends the drag without an error', async () => {
  const { element, handle, item } = grid();
  const net = dotnet();
  attachGrid(element, net);
  const step = pitch(metrics());
  const gone = () => { throw new Error('NotFoundError'); };
  element.setPointerCapture = gone;
  element.releasePointerCapture = gone;
  handle.releasePointerCapture = gone;
  element.dispatch('pointerdown', pointer(handle, item.rect.left + 10, item.rect.top + 10));
  element.dispatch('pointermove', pointer(handle, item.rect.left + 10 + step.x, item.rect.top + 10));
  element.dispatch('pointerup', pointer(handle, item.rect.left + 10 + step.x, item.rect.top + 10));
  await settle();
  assert.deepEqual(net.calls, [['DragTo', 'sales', 3, 1], ['EndDrag', 'sales']]);
  detachGrid(element);
});

test('a press without a move leaves the click to pick the block up', async () => {
  const { element, handle, item } = grid();
  const net = dotnet();
  attachGrid(element, net);
  element.dispatch('pointerdown', pointer(handle, item.rect.left + 10, item.rect.top + 10));
  element.dispatch('pointerup', pointer(handle, item.rect.left + 10, item.rect.top + 10));
  await settle();
  assert.deepEqual(net.calls, []);
  assert.equal(element.captured, null);
  assert.equal(element.listeners.get('click:true')?.size ?? 0, 0);
  detachGrid(element);
});

test('the corner resizes, and Escape or a lost pointer cancels', async () => {
  const { element, corner, handle, item } = grid();
  const net = dotnet();
  attachGrid(element, net);
  const step = pitch(metrics());

  const down = pointer(corner, item.rect.right, item.rect.bottom);
  element.dispatch('pointerdown', down);
  assert.equal(down.prevented, true);
  element.dispatch('pointermove', pointer(corner, item.rect.right + step.x, item.rect.bottom + step.y));
  element.dispatch('keydown', { key: 'Escape', target: corner, preventDefault() {} });
  await settle();
  assert.deepEqual(net.calls, [['ResizeTo', 'sales', 5, 4], ['CancelDrag', 'sales']]);

  net.calls.length = 0;
  element.dispatch('pointerdown', pointer(handle, item.rect.left + 10, item.rect.top + 10));
  element.dispatch('pointermove', pointer(handle, item.rect.left + 10 + step.x, item.rect.top + 10));
  element.dispatch('pointercancel', pointer(handle, 0, 0));
  await settle();
  assert.deepEqual(net.calls, [['DragTo', 'sales', 3, 1], ['CancelDrag', 'sales']]);
  detachGrid(element);
});

test('a grid that is not editable, or a press outside a handle, starts nothing', async () => {
  const { element, handle, item } = grid();
  const net = dotnet();
  attachGrid(element, net);
  element.dispatch('pointerdown', pointer(item, 342, 156));
  element.dispatch('pointermove', pointer(item, 600, 400));
  delete element.attrs['data-editable'];
  element.dispatch('pointerdown', pointer(handle, 342, 156));
  element.dispatch('pointermove', pointer(handle, 600, 400));
  await settle();
  assert.deepEqual(net.calls, []);
  detachGrid(element);
});

test('in a right-to-left page the columns are counted from the right', async () => {
  direction = 'rtl';
  const { element, handle, item } = grid();
  // The same block, mirrored: column 2 from the right.
  const step = pitch(metrics(true));
  const right = box.right - 2 * step.x;
  item.rect = { left: right - (4 * step.x - 16), top: item.rect.top, right, bottom: item.rect.bottom };
  const net = dotnet();
  attachGrid(element, net);
  element.dispatch('pointerdown', pointer(handle, right - 10, item.rect.top + 10));
  element.dispatch('pointermove', pointer(handle, right - 10 - step.x, item.rect.top + 10));
  await settle();
  assert.deepEqual(net.calls, [['DragTo', 'sales', 3, 1]]);
  detachGrid(element);
});

test('the arrow keys do not scroll the page while a block is picked up', () => {
  const { element, item, handle } = grid();
  attachGrid(element, dotnet());
  let prevented = false;
  element.dispatch('keydown', { key: 'ArrowDown', target: handle, preventDefault() { prevented = true; } });
  assert.equal(prevented, false);
  item.attrs['data-grabbed'] = '';
  element.dispatch('keydown', { key: 'ArrowDown', target: handle, preventDefault() { prevented = true; } });
  assert.equal(prevented, true);
  detachGrid(element);
});
