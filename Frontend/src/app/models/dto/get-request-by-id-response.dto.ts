import { Request } from '../interfaces/request.interface';

export interface GetRequestByIdResponse {
  success: boolean;
  message?: string;
  data?: Request;
}
