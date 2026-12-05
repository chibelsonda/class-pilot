/// <reference lib="webworker" />
import { solveSchedule } from '@/engine/solvers/backtrackingSolver';

type IncomingMessage =
  { type: 'solve'; request_id: string; problem: unknown } | { type: 'cancel'; request_id: string };

const cancelledRequests = new Set<string>();

self.addEventListener('message', (event: MessageEvent<IncomingMessage>) => {
  const message = event.data;
  if (message.type === 'cancel') {
    cancelledRequests.add(message.request_id);
    return;
  }

  cancelledRequests.delete(message.request_id);
  const result = solveSchedule(message.problem, {
    isCancelled: () => cancelledRequests.has(message.request_id),
    onProgress: (progress) =>
      self.postMessage({ type: 'progress', request_id: message.request_id, progress }),
  });
  self.postMessage({ type: 'result', request_id: message.request_id, result });
  cancelledRequests.delete(message.request_id);
});

export {};
