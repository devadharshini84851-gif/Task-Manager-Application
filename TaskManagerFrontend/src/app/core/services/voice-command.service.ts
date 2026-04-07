import { Injectable, NgZone } from '@angular/core';
import { BehaviorSubject, Subject } from 'rxjs';

export interface VoiceFormData {
  [key: string]: string;
}

@Injectable({ providedIn: 'root' })
export class VoiceCommandService {
  private recognition: any = null;
  private synthesis = window.speechSynthesis;

  private accumulatedFinal = '';
  private userStopped = false;
  private recording = false;

  private _isListening = new BehaviorSubject<boolean>(false);
  isListening$ = this._isListening.asObservable();

  private _liveTranscript = new BehaviorSubject<string>('');
  liveTranscript$ = this._liveTranscript.asObservable();

  private _finalTranscript = new Subject<string>();
  finalTranscript$ = this._finalTranscript.asObservable();

  private _error = new Subject<string>();
  error$ = this._error.asObservable();

  private pendingTaskFormData: VoiceFormData | null = null;
  private pendingUserFormData: VoiceFormData | null = null;

  taskFormData$ = new Subject<VoiceFormData>();
  userFormData$ = new Subject<VoiceFormData>();

  constructor(private ngZone: NgZone) {}

  isSpeechRecognitionSupported(): boolean {
    return !!(
      (window as any).SpeechRecognition ||
      (window as any).webkitSpeechRecognition
    );
  }

  startListening(): void {
    if (!this.isSpeechRecognitionSupported()) {
      this._error.next('Speech recognition not supported in this browser');
      return;
    }

    this.accumulatedFinal = '';
    this.userStopped = false;
    this.recording = true;
    this._liveTranscript.next('');
    this._isListening.next(true);

    this.createAndStartRecognition();
  }

  stopListening(): void {
    this.userStopped = true;
    this.recording = false;
    this._isListening.next(false);

    if (this.recognition) {
      try { this.recognition.stop(); } catch (_) {}
    }

    const finalText = this._liveTranscript.getValue().trim();
    if (finalText) {
      this.ngZone.run(() => this._finalTranscript.next(finalText));
    }
  }

  private createAndStartRecognition(): void {
    if (this.recognition) {
      try { this.recognition.abort(); } catch (_) {}
      this.recognition = null;
    }

    const SpeechRecognition = (window as any).SpeechRecognition || (window as any).webkitSpeechRecognition;
    const rec = new SpeechRecognition();
    rec.continuous = true;
    rec.interimResults = true;
    rec.lang = 'en-US';
    rec.maxAlternatives = 1;

    rec.onresult = (event: any) => {
      this.ngZone.run(() => {
        let sessionFinal = '';
        let interim = '';

        for (let i = 0; i < event.results.length; i++) {
          if (event.results[i].isFinal) {
            sessionFinal += event.results[i][0].transcript;
          } else {
            interim += event.results[i][0].transcript;
          }
        }

        const full = (this.accumulatedFinal + sessionFinal + ' ' + interim).trim();
        this._liveTranscript.next(full);
      });
    };

    rec.onerror = (event: any) => {
      if (event.error === 'aborted') return;

      if (event.error === 'no-speech') {
        if (this.recording && !this.userStopped) {
          this.restartRecognition();
        }
        return;
      }

      this.ngZone.run(() => {
        this._error.next(event.error);
        this.recording = false;
        this._isListening.next(false);
      });
    };

    rec.onend = () => {
      if (this.userStopped || !this.recording) {
        this.recognition = null;
        return;
      }

      const currentLive = this._liveTranscript.getValue();
      this.accumulatedFinal = currentLive + ' ';
      this.restartRecognition();
    };

    this.recognition = rec;
    try {
      rec.start();
    } catch (e) {
      this.ngZone.run(() => {
        this._error.next('Could not start speech recognition');
        this.recording = false;
        this._isListening.next(false);
      });
    }
  }

  private restartRecognition(): void {
    if (!this.recording || this.userStopped) return;

    setTimeout(() => {
      if (this.recording && !this.userStopped) {
        this.createAndStartRecognition();
      }
    }, 100);
  }

  speak(text: string): void {
    this.synthesis.cancel();
    const utterance = new SpeechSynthesisUtterance(text);
    utterance.lang = 'en-US';
    utterance.rate = 1;
    utterance.pitch = 1;
    this.synthesis.speak(utterance);
  }

  stopSpeaking(): void {
    this.synthesis.cancel();
  }

  setTaskFormData(data: VoiceFormData): void {
    this.pendingTaskFormData = data;
    this.taskFormData$.next(data);
  }

  consumeTaskFormData(): VoiceFormData | null {
    const data = this.pendingTaskFormData;
    this.pendingTaskFormData = null;
    return data;
  }

  setUserFormData(data: VoiceFormData): void {
    this.pendingUserFormData = data;
    this.userFormData$.next(data);
  }

  consumeUserFormData(): VoiceFormData | null {
    const data = this.pendingUserFormData;
    this.pendingUserFormData = null;
    return data;
  }
}
