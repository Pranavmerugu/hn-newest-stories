import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_ROUTES } from '../constants/app.constants';
import { PagedResult, Story, StoryQuery } from '../models/story.model';
import { API_BASE_URL } from './api-base-url.token';

/** Thin HTTP gateway to the backend; no state, no UI concerns. */
@Injectable({ providedIn: 'root' })
export class StoriesApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getStories(query: StoryQuery): Observable<PagedResult<Story>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);

    // Omit empty criteria so the request (and any HTTP cache key) stays canonical.
    if (query.search) {
      params = params.set('search', query.search);
    }
    if (query.author) {
      params = params.set('author', query.author);
    }

    return this.http.get<PagedResult<Story>>(`${this.baseUrl}${API_ROUTES.stories}`, { params });
  }

  getAuthors(): Observable<string[]> {
    return this.http.get<string[]>(`${this.baseUrl}${API_ROUTES.authors}`);
  }
}
