export class ObjectPool {
  constructor(factory) {
    this.factory = factory;
    this.freeList = [];
    this.busyList = new Set();
  }

  acquire() {
    const item = this.freeList.pop() || this.factory();
    this.busyList.add(item);
    return item;
  }

  release(item) {
    if (!this.busyList.has(item)) {
      return;
    }

    this.busyList.delete(item);
    this.freeList.push(item);
  }

  releaseAll() {
    this.busyList.forEach((item) => {
      this.freeList.push(item);
    });
    this.busyList.clear();
  }
}
