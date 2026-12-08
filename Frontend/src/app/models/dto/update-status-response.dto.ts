import { Request } from '../interfaces/request.interface';

export interface UpdateStatusResponse {
  success: boolean;
  message?: string;
  data?: Request;
}
