import { onBeforeUnmount } from 'vue';
import type { SchedulingProblem, SolverProgress, SolverResult } from '@/engine/domain/types';

interface WorkerProgressMessage {
  type: 'progress';
  request_id: string;
  progress: SolverProgress;
}

interface WorkerResultMessage {
  type: 'result';
  request_id: string;
  result: SolverResult;
}

type WorkerMessage = WorkerProgressMessage | WorkerResultMessage;

export function useScheduleWorker() {
  let worker: Worker | null = null;
  let activeReject: ((reason: Error) => void) | null = null;

  function createWorker(): Worker {
    return new Worker(new URL('../../../workers/scheduler.worker.ts', import.meta.url), {
      type: 'module',
    });
  }

  function solve(
    problem: SchedulingProblem,
    onProgress: (progress: SolverProgress) => void,
  ): Promise<SolverResult> {
    cancel();
    worker = createWorker();
    const requestId = crypto.randomUUID();

    return new Promise((resolve, reject) => {
      activeReject = reject;
      if (!worker) return;
      worker.onerror = () => {
        activeReject = null;
        reject(new Error('The scheduling worker stopped unexpectedly.'));
      };
      worker.onmessage = (event: MessageEvent<WorkerMessage>) => {
        if (event.data.request_id !== requestId) return;
        if (event.data.type === 'progress') onProgress(event.data.progress);
        if (event.data.type === 'result') {
          activeReject = null;
          worker?.terminate();
          worker = null;
          resolve(event.data.result);
        }
      };
      worker.postMessage({ type: 'solve', request_id: requestId, problem });
    });
  }

  function cancel(): void {
    if (!worker) return;
    worker.terminate();
    worker = null;
    activeReject?.(new Error('Schedule generation was cancelled.'));
    activeReject = null;
  }

  onBeforeUnmount(cancel);
  return { solve, cancel };
}
