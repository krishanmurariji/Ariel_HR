import { Injectable } from '@angular/core';
import {
  HttpInterceptor, HttpRequest, HttpHandler,
  HttpEvent, HttpErrorResponse,
} from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { OAuthService } from 'angular-oauth2-oidc';

/**
 * OpenIddict returns HTTP 403 (not 401) when an access token is expired or
 * revoked (error ID2095 / ID2096).  ABP's built-in OAuth interceptor only
 * watches for 401, so the 403 propagates to the global error handler and
 * shows a full-screen undismissable overlay.
 *
 * This interceptor detects the OpenIddict 403 pattern and redirects the user
 * to the login page, which is the same behaviour as a normal session expiry.
 */
@Injectable()
export class TokenExpiredInterceptor implements HttpInterceptor {
  constructor(private oauthService: OAuthService) {}

  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    return next.handle(req).pipe(
      catchError((error: HttpErrorResponse) => {
        if (error.status === 403) {
          // OpenIddict sets WWW-Authenticate with error=invalid_token for expired tokens.
          // Check the header or the response body for the OpenIddict error URI pattern.
          const wwwAuth = error.headers?.get('WWW-Authenticate') ?? '';
          const isTokenExpiry =
            wwwAuth.includes('invalid_token') ||
            wwwAuth.includes('ID2095') ||
            wwwAuth.includes('ID2096') ||
            (typeof error.error === 'object' && error.error?.error_uri?.includes('openiddict.com'));

          if (isTokenExpiry) {
            // Token is expired — log out and redirect to login.
            this.oauthService.logOut();
            return throwError(() => error);
          }
        }
        return throwError(() => error);
      })
    );
  }
}
