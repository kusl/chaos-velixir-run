# 0007 Per-client outboxes over the circuit

Status: accepted

- Transport is the Blazor circuit itself: JS calls `[JSInvokable]` methods, the server calls the module's `apply`. No separate SignalR hub and no extra JavaScript client.
- Each island owns a bounded channel (`Outbox<T>`) drained by one pump that sends batches in order and waits for the browser to finish each batch. A full outbox, a failed call or a 20 s stall drops the subscriber.
- The pump waits until the island's module has been attached. JavaScript can call `Join` before `attach` has returned to .NET, and an earlier send would fault the outbox.
- .NET calls JavaScript only inside a `try` with a `catch` (analyzer BL0016). `JsModule` ignores `JSDisconnectedException` alone, because the circuit is already being disposed; any other failure still reaches the error bar or faults the outbox.
- Subscribing enqueues a snapshot under the same lock as updates, so nothing is missed or duplicated.
- Board deltas carry `version` and `previous`; a gap triggers a fresh snapshot. Canvas updates carry an offset per stroke; a gap triggers a fresh snapshot. Slots and latency deltas use the board rules; a latency `state` update only carries `running`, and latency snapshots and changed deltas carry `boards` (ADR 0020).
- The browser pings every 25 s and resubscribes when the server says it was dropped, and resubscribes after every reconnect.
