import { ComponentFixture, TestBed } from '@angular/core/testing';
import { aStory } from '../../../../testing/story-fixtures';
import { Story } from '../../../core/models/story.model';
import { StoryRow } from './story-row';

describe('StoryRow', () => {
  let fixture: ComponentFixture<StoryRow>;
  let element: HTMLElement;

  async function render(story: Story, rank = 1) {
    fixture = TestBed.createComponent(StoryRow);
    fixture.componentRef.setInput('story', story);
    fixture.componentRef.setInput('rank', rank);
    await fixture.whenStable();
    element = fixture.nativeElement;
  }

  const titleLink = () => element.querySelector<HTMLAnchorElement>('.story__link')!;

  it('links the title to the article and shows its domain', async () => {
    await render(aStory({ url: 'https://example.com/post', domain: 'example.com', title: 'Hello' }));

    expect(titleLink().textContent).toContain('Hello');
    expect(titleLink().getAttribute('href')).toBe('https://example.com/post');
    expect(element.querySelector('.story__domain')?.textContent).toBe('example.com');
    expect(element.querySelector('.story__badge')).toBeNull();
  });

  it('falls back to the HN discussion and shows a badge when there is no URL', async () => {
    await render(aStory({ id: 42, url: null, domain: null, hnUrl: 'https://news.ycombinator.com/item?id=42' }));

    expect(titleLink().getAttribute('href')).toBe('https://news.ycombinator.com/item?id=42');
    expect(element.querySelector('.story__badge')?.textContent).toContain('Discussion');
    expect(element.querySelector('.story__domain')).toBeNull();
  });

  it('opens external links safely in a new tab and says so to screen readers', async () => {
    await render(aStory());

    for (const link of element.querySelectorAll('a')) {
      expect(link.getAttribute('target')).toBe('_blank');
      expect(link.getAttribute('rel')).toBe('noopener noreferrer');
      expect(link.textContent).toContain('opens in a new tab');
    }
  });

  it('shows score, author, relative time and comment count', async () => {
    const publishedAt = new Date(Date.now() - 3 * 3600 * 1000).toISOString();
    await render(aStory({ score: 1, author: 'pg', commentCount: 57, publishedAt }));

    const meta = element.querySelector('.story__meta')!.textContent!.replace(/\s+/g, ' ');
    expect(meta).toContain('1 point');
    expect(meta).toContain('by pg');
    expect(meta).toContain('3 hours ago');
    expect(meta).toContain('57 comments');
    expect(element.querySelector('time')?.getAttribute('datetime')).toBe(publishedAt);
  });

  it('emits the author when the author name is clicked', async () => {
    await render(aStory({ author: 'dang' }));
    const emitted: string[] = [];
    fixture.componentInstance.authorSelected.subscribe((a) => emitted.push(a));

    const authorButton = element.querySelector<HTMLButtonElement>('.story__author')!;
    authorButton.click();

    expect(emitted).toEqual(['dang']);
    expect(authorButton.getAttribute('aria-label')).toBe('Show only stories by dang');
  });

  it('renders the rank', async () => {
    await render(aStory(), 21);

    expect(element.querySelector('.story__rank')?.textContent).toBe('21');
  });
});
