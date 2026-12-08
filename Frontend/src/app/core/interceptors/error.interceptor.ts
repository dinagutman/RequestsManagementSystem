import { Injectable } from '@angular/core';
import {
  HttpInterceptor,
  HttpRequest,
  HttpHandler,
  HttpEvent,
  HttpErrorResponse
} from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';

/**
 * HTTP Error Interceptor
 * Handles all HTTP errors centrally and provides consistent error messages
 */
@Injectable()
export class ErrorInterceptor implements HttpInterceptor {

  intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    return next.handle(request).pipe(
      catchError((error: HttpErrorResponse) => {
        const errorResponse = this.createErrorResponse(error);
        console.error('HTTP Error:', errorResponse);
        return throwError(() => errorResponse);
      })
    );
  }

  private createErrorResponse(error: HttpErrorResponse): AppError {
    let message = 'אירעה שגיאה לא צפויה';
    let code = 'UNKNOWN_ERROR';

    switch (error.status) {
      case 0:
        message = 'לא ניתן להתחבר לשרת. אנא בדוק את החיבור לרשת.';
        code = 'CONNECTION_ERROR';
        break;
      case 400:
        message = error.error?.message || 'הבקשה אינה תקינה';
        code = error.error?.code || 'BAD_REQUEST';
        break;
      case 404:
        message = error.error?.message || 'המשאב המבוקש לא נמצא';
        code = 'NOT_FOUND';
        break;
      case 409:
        message = 'הנתונים עודכנו על ידי משתמש אחר. אנא רענן ונסה שוב.';
        code = 'CONFLICT';
        break;
      case 500:
        message = 'שגיאת שרת פנימית. אנא נסה שוב מאוחר יותר.';
        code = 'SERVER_ERROR';
        break;
      default:
        if (error.error?.message) {
          message = error.error.message;
        }
    }

    return {
      status: error.status,
      code,
      message,
      timestamp: new Date()
    };
  }
}

export interface AppError {
  status: number;
  code: string;
  message: string;
  timestamp: Date;
}
