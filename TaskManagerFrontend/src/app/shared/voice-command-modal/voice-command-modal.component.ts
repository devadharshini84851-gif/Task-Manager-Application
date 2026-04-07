import { Component, EventEmitter, Input, OnDestroy, OnInit, Output, ChangeDetectorRef } from '@angular/core';
import { Subscription } from 'rxjs';
import { VoiceCommandService, VoiceFormData } from '../../core/services/voice-command.service';

@Component({
  selector: 'app-voice-command-modal',
  templateUrl: './voice-command-modal.component.html',
  styleUrls: ['./voice-command-modal.component.scss'],
  standalone: false
})
export class VoiceCommandModalComponent implements OnInit, OnDestroy {
  @Input() mode: 'creator' | 'admin' = 'creator';
  @Input() visible = false;
  @Output() visibleChange = new EventEmitter<boolean>();
  @Output() navigateToForm = new EventEmitter<void>();

  activeTab: 'fill-form' | 'read-tasks' = 'fill-form';
  isListening = false;
  capturedValues: VoiceFormData = {};
  currentTranscript = '';
  errorMessage = '';
  step: 'idle' | 'listening' | 'captured' | 'done' = 'idle';
  isSupported = false;

  taskReadText = '';
  isSpeaking = false;

  private finalSub!: Subscription;
  private liveSub!: Subscription;
  private listeningSub!: Subscription;
  private errorSub!: Subscription;

  constructor(
    private voiceService: VoiceCommandService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.isSupported = this.voiceService.isSpeechRecognitionSupported();

    this.liveSub = this.voiceService.liveTranscript$.subscribe(text => {
      if (this.step === 'listening') {
        this.currentTranscript = text;
        this.cdr.detectChanges();
      }
    });

    this.finalSub = this.voiceService.finalTranscript$.subscribe(text => {
      this.currentTranscript = text;
      this.parseTranscript(text);
      this.step = 'captured';
      this.errorMessage = '';
      this.cdr.detectChanges();
    });

    this.listeningSub = this.voiceService.isListening$.subscribe(listening => {
      this.isListening = listening;
      this.cdr.detectChanges();
    });

    this.errorSub = this.voiceService.error$.subscribe(err => {
      this.errorMessage = err === 'no-speech' ? 'No speech detected. Try again.' : `Error: ${err}`;
      this.step = 'idle';
      this.cdr.detectChanges();
    });
  }

  ngOnDestroy(): void {
    this.finalSub?.unsubscribe();
    this.liveSub?.unsubscribe();
    this.listeningSub?.unsubscribe();
    this.errorSub?.unsubscribe();
    this.voiceService.stopListening();
    this.voiceService.stopSpeaking();
  }

  get samplePhrase(): string {
    if (this.mode === 'creator') {
      return '"Add functionality bug in reports page, description Fix crash on load, category Frontend, deadline 20 April 2026, priority High, comment Urgent"';
    }
    return '"Add Creator Name Akash EmailId akash at gmail dot com"';
  }

  get fieldLabels(): string[] {
    if (this.mode === 'creator') {
      return ['Title', 'Description', 'Category', 'Deadline', 'Priority', 'Comment'];
    }
    return ['Add', '[Role]', 'Name', '[FullName]', 'EmailId', '[Email]'];
  }

  close(): void {
    this.voiceService.stopListening();
    this.voiceService.stopSpeaking();
    this.resetState();
    this.visible = false;
    this.visibleChange.emit(false);
  }

  resetState(): void {
    this.capturedValues = {};
    this.currentTranscript = '';
    this.errorMessage = '';
    this.step = 'idle';
    this.taskReadText = '';
    this.isSpeaking = false;
    this.activeTab = 'fill-form';
  }

  toggleListening(): void {
    if (this.isListening) {
      this.voiceService.stopListening();
    } else {
      this.errorMessage = '';
      this.currentTranscript = '';
      this.capturedValues = {};
      this.step = 'listening';
      this.voiceService.startListening();
    }
  }


  private parseTranscript(text: string): void {
    if (this.mode === 'creator') {
      this.parseCreatorSentence(text);
    } else {
      this.parseAdminSentence(text);
    }
  }

  private cleanTranscript(raw: string): string {
    let t = raw;
    t = t.replace(/\.(?=[A-Z])/g, ' ');
    t = t.replace(/(?<=[a-z])\.(?=\s|$)/g, '');
    t = t.replace(/\s+/g, ' ').trim();
    return t;
  }

  private parseCreatorSentence(text: string): void {
    const result: VoiceFormData = {};
    let cleaned = this.cleanTranscript(text);

    cleaned = cleaned.replace(/^\s*(?:add|user)\s+/i, '');

    const markers = [
      { key: 'title', regex: /\btitle\b/i },
      { key: 'description', regex: /\b(?:description|desc)\b/i },
      { key: 'categoryTag', regex: /\b(?:category\s*tag|category|tag)\b/i },
      { key: 'deadline', regex: /\b(?:deadline|dead\s*line|due\s*date)\b/i },
      { key: 'priority', regex: /\bpriority\b/i },
      { key: 'comment', regex: /\b(?:comments?|note)\b/i }
    ];

    const found: { key: string; start: number; end: number }[] = [];
    for (const m of markers) {
      const match = m.regex.exec(cleaned);
      if (match) {
        found.push({ key: m.key, start: match.index, end: match.index + match[0].length });
      }
    }
    found.sort((a, b) => a.start - b.start);

    if (found.length > 0 && found[0].start > 0 && !found.some(f => f.key === 'title')) {
      const preText = cleaned.substring(0, found[0].start).replace(/^[\s,:;\-\u2013\u2014]+|[\s,:;\-\u2013\u2014.]+$/g, '').trim();
      if (preText) {
        result['title'] = preText;
      }
    }

    for (let i = 0; i < found.length; i++) {
      const valueStart = found[i].end;
      const valueEnd = i + 1 < found.length ? found[i + 1].start : cleaned.length;
      let value = cleaned.substring(valueStart, valueEnd).replace(/^[\s,:;\-–—]+|[\s,:;\-–—.]+$/g, '').trim();
      if (value) {
        result[found[i].key] = value;
      }
    }

    if (found.length === 0 && cleaned.trim()) {
      result['title'] = cleaned.trim();
    }

    if (result['priority']) {
      const p = result['priority'].toLowerCase();
      if (p.includes('high')) result['priority'] = 'High';
      else if (p.includes('medium') || p.includes('med')) result['priority'] = 'Medium';
      else if (p.includes('low')) result['priority'] = 'Low';
    }

    if (result['deadline']) {
      const parsed = this.parseSpokenDate(result['deadline']);
      if (parsed) {
        result['deadline'] = parsed;
      }
    }

    this.capturedValues = result;
  }

  private parseAdminSentence(text: string): void {
    const result: VoiceFormData = {};

    let cleaned = this.cleanTranscript(text);

    cleaned = cleaned.replace(/e[\s\-.]?mail[\s\-.]?i\.?d\.?/gi, 'emailid');
    cleaned = cleaned.replace(/e[\s\-.]?mail\b/gi, 'email');

    cleaned = cleaned.replace(/\.at\b/gi, '@');
    cleaned = cleaned.replace(/\bAt\b/g, '@');

    const roleMatch = cleaned.match(/^(?:add|user)\s+(.+?)\s+name\b/i);
    if (roleMatch) {
      const spoken = roleMatch[1].replace(/[.,]/g, '').trim().toLowerCase();
      if (spoken.includes('admin')) result['role'] = 'Admin';
      else if (spoken.includes('creator')) result['role'] = 'Creator';
      else if (spoken.includes('assignee')) result['role'] = 'Assignee';
      else result['role'] = spoken.charAt(0).toUpperCase() + spoken.slice(1);
    }

    const nameMatch = cleaned.match(/\bname\s+(.+?)\s+(?:emailid|email)\b/i);
    if (nameMatch) {
      result['fullName'] = nameMatch[1].replace(/[.,;:\-–—]+$/g, '').trim();
    } else {
      const fallback = cleaned.match(/\bname\s+(.+)/i);
      if (fallback) {
        result['fullName'] = fallback[1].replace(/[.,;:\-–—]+$/g, '').trim();
      }
    }

    const emailMatch = cleaned.match(/(?:emailid|email)\s+(.+)/i);
    if (emailMatch) {
      let email = emailMatch[1].trim();
      email = email
        .replace(/\s+at\s+/gi, '@')
        .replace(/\s*@\s*/g, '@')
        .replace(/\s+dot\s+/gi, '.')
        .replace(/\s+/g, '')
        .replace(/[.,;:\-\u2013\u2014]+$/, '')
        .toLowerCase();
      result['email'] = email;
    }

    if (Object.keys(result).length === 0 && text.trim()) {
      result['fullName'] = text.trim();
    }

    this.capturedValues = result;
  }

  private parseSpokenDate(spoken: string): string | null {
    let s = spoken
      .replace(/\b(?:is\s+on|is|on|the|of)\b/gi, '')
      .replace(/\s+/g, ' ')
      .trim();

    s = s.replace(/(\d{1,2})(?:st|nd|rd|th)\b/gi, '$1');

    const months: Record<string, string> = {
      january: '01', february: '02', march: '03', april: '04',
      may: '05', june: '06', july: '07', august: '08',
      september: '09', october: '10', november: '11', december: '12'
    };

    const currentYear = new Date().getFullYear().toString();

    for (const [name, num] of Object.entries(months)) {
      // DD Month YYYY
      const dmyMatch = s.match(new RegExp(`(\\d{1,2})\\s+${name}\\s+(\\d{4})`, 'i'));
      if (dmyMatch) {
        const day = dmyMatch[1].padStart(2, '0');
        return `${dmyMatch[2]}-${num}-${day}T00:00`;
      }
      // Month DD YYYY
      const mdyMatch = s.match(new RegExp(`${name}\\s+(\\d{1,2})\\s+(\\d{4})`, 'i'));
      if (mdyMatch) {
        const day = mdyMatch[1].padStart(2, '0');
        return `${mdyMatch[2]}-${num}-${day}T00:00`;
      }
      // DD Month (no year — assume current year)
      const dmMatch = s.match(new RegExp(`(\\d{1,2})\\s+${name}\\b`, 'i'));
      if (dmMatch) {
        const day = dmMatch[1].padStart(2, '0');
        return `${currentYear}-${num}-${day}T00:00`;
      }
      // Month DD (no year — assume current year)
      const mdMatch = s.match(new RegExp(`${name}\\s+(\\d{1,2})\\b`, 'i'));
      if (mdMatch) {
        const day = mdMatch[1].padStart(2, '0');
        return `${currentYear}-${num}-${day}T00:00`;
      }
    }

    return null;
  }

  editField(key: string): void {
    const newVal = prompt(`Edit "${key}":`, this.capturedValues[key] || '');
    if (newVal !== null) {
      this.capturedValues[key] = newVal;
      this.cdr.detectChanges();
    }
  }

  confirmAll(): void {
    this.step = 'done';
    if (this.mode === 'creator') {
      this.voiceService.setTaskFormData(this.capturedValues);
    } else {
      this.voiceService.setUserFormData(this.capturedValues);
    }
  }

  retryRecording(): void {
    this.currentTranscript = '';
    this.capturedValues = {};
    this.step = 'idle';
    this.errorMessage = '';
  }

  goToForm(): void {
    this.navigateToForm.emit();
    this.close();
  }

  @Input() taskDetailsToRead = '';

  readTaskDetails(): void {
    if (!this.taskDetailsToRead) {
      this.taskReadText = 'No task details available. Navigate to a task first.';
      return;
    }
    this.isSpeaking = true;
    this.taskReadText = this.taskDetailsToRead;
    this.voiceService.speak(this.taskDetailsToRead);
    const checkDone = setInterval(() => {
      if (!window.speechSynthesis.speaking) {
        this.isSpeaking = false;
        clearInterval(checkDone);
        this.cdr.detectChanges();
      }
    }, 200);
  }

  stopReading(): void {
    this.voiceService.stopSpeaking();
    this.isSpeaking = false;
  }
}
