import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { RealtimeService } from '../services/realtime.service';

export const realtimeInterceptor: HttpInterceptorFn = (req, next) => {
  const realtime = inject(RealtimeService);
  const connId = realtime.connectionId();

  if (!connId || !req.url.includes('/api/')) {
    return next(req);
  }

  return next(
    req.clone({
      setHeaders: {
        'X-SignalR-Connection-Id': connId
      }
    })
  );
};
