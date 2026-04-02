export class ShardedStore {
  constructor(initialState) {
    this.state = initialState;
    this.listeners = [];
  }

  subscribe(listener) {
    this.listeners.push(listener);
    listener(this.state);

    return () => {
      this.listeners = this.listeners.filter((entry) => entry !== listener);
    };
  }

  patch(shardName, nextShard) {
    this.state = {
      ...this.state,
      [shardName]: {
        ...this.state[shardName],
        ...nextShard,
      },
    };
    this.emit();
  }

  emit() {
    for (let index = 0; index < this.listeners.length; index += 1) {
      this.listeners[index](this.state);
    }
  }
}
