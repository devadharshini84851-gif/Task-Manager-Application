import { Component, Input, Output, EventEmitter, OnInit, ViewChild, ElementRef, HostListener } from '@angular/core';
import { UserService } from '../../core/services/user.service';

@Component({
  selector: 'app-mention-input',
  templateUrl: './mention-input.component.html',
  styleUrls: ['./mention-input.component.scss'],
  standalone: false
})
export class MentionInputComponent implements OnInit {
  @Input() value: string | undefined = '';
  @Output() valueChange = new EventEmitter<string>();
  @Input() placeholder = '';
  @Input() inputType: 'input' | 'textarea' = 'input';
  @Input() rows = 2;

  @ViewChild('inputEl') inputEl!: ElementRef<HTMLInputElement | HTMLTextAreaElement>;

  users: { id: number; fullName: string }[] = [];
  filteredUsers: { id: number; fullName: string }[] = [];
  showDropdown = false;
  mentionStartIndex = -1;

  constructor(private userService: UserService) {}

  ngOnInit(): void {
    this.userService.getMentionableUsers().subscribe(users => {
      this.users = users;
    });
  }

  onInput(event: Event): void {
    const el = event.target as HTMLInputElement | HTMLTextAreaElement;
    this.value = el.value;
    this.valueChange.emit(this.value);

    const cursorPos = el.selectionStart ?? 0;
    const textBeforeCursor = (this.value || '').substring(0, cursorPos);
    const atIndex = textBeforeCursor.lastIndexOf('@');

    if (atIndex >= 0) {
      const charBefore = atIndex > 0 ? textBeforeCursor[atIndex - 1] : ' ';
      if (charBefore === ' ' || charBefore === '\n' || atIndex === 0) {
        const query = textBeforeCursor.substring(atIndex + 1).toLowerCase();
        if (!query.includes(' ')) {
          this.mentionStartIndex = atIndex;
          this.filteredUsers = this.users.filter(u => u.fullName.toLowerCase().includes(query));
          this.showDropdown = this.filteredUsers.length > 0;
          return;
        }
      }
    }
    this.showDropdown = false;
  }

  selectUser(user: { id: number; fullName: string }): void {
    const el = this.inputEl.nativeElement;
    const cursorPos = el.selectionStart ?? 0;
    const val = this.value || '';
    const before = val.substring(0, this.mentionStartIndex);
    const after = val.substring(cursorPos);
    const mention = `@${user.fullName} `;
    this.value = before + mention + after;
    this.valueChange.emit(this.value);
    this.showDropdown = false;

    setTimeout(() => {
      const newPos = before.length + mention.length;
      el.focus();
      el.setSelectionRange(newPos, newPos);
    });
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    const el = (event.target as HTMLElement);
    if (!el.closest('.mention-wrapper')) {
      this.showDropdown = false;
    }
  }
}
