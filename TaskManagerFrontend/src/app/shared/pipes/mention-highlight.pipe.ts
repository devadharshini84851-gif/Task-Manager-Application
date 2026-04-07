import { Pipe, PipeTransform } from '@angular/core';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';

@Pipe({ name: 'mentionHighlight', standalone: false })
export class MentionHighlightPipe implements PipeTransform {
  constructor(private sanitizer: DomSanitizer) {}

  transform(value: string | null | undefined): SafeHtml {
    if (!value) return '';
    const escaped = value.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
    const highlighted = escaped.replace(/@[\w\s]+?(?=\s@|\s[^@]|$)/g, match => {
      return `<span class="mention-tag">${match}</span>`;
    });
    return this.sanitizer.bypassSecurityTrustHtml(highlighted);
  }
}
