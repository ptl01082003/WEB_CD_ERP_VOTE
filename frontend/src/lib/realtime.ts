import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
} from "@microsoft/signalr";

export function createRealtimeConnection(onRefresh: () => void): HubConnection {
  // Tach rieng SignalR client thanh 1 module de sau nay co the doi sang
  // WebSocket khac ma khong can sua component.
  const connection = new HubConnectionBuilder()
    .withUrl("/hubs/dashboard")
    .withAutomaticReconnect()
    .build();

  connection.on("dashboard-updated", onRefresh);

  if (connection.state === HubConnectionState.Disconnected) {
    connection.start().catch(() => undefined);
  }

  return connection;
}
