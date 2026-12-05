import type { UUID } from '@/shared/schemas/identifiers';
import type { SubscriptionChangeValues } from '../schemas/subscription';
import { cancelBillingRequest, requestSubscriptionChange } from './subscriptionsService';

export interface BillingProvider {
  requestChange(schoolUuid: UUID, values: SubscriptionChangeValues): Promise<void>;
  cancelRequest(schoolUuid: UUID, requestUuid: UUID): Promise<void>;
}

class ManualBillingProvider implements BillingProvider {
  async requestChange(schoolUuid: UUID, values: SubscriptionChangeValues): Promise<void> {
    await requestSubscriptionChange(schoolUuid, values);
  }

  async cancelRequest(schoolUuid: UUID, requestUuid: UUID): Promise<void> {
    await cancelBillingRequest(schoolUuid, requestUuid);
  }
}

export const billingProvider: BillingProvider = new ManualBillingProvider();
