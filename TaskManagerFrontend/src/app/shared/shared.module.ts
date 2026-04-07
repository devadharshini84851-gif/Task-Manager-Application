import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MentionInputComponent } from './mention-input/mention-input.component';
import { MentionHighlightPipe } from './pipes/mention-highlight.pipe';
import { VoiceCommandModalComponent } from './voice-command-modal/voice-command-modal.component';

@NgModule({
  declarations: [
    MentionInputComponent,
    MentionHighlightPipe,
    VoiceCommandModalComponent
  ],
  imports: [
    CommonModule
  ],
  exports: [
    MentionInputComponent,
    MentionHighlightPipe,
    VoiceCommandModalComponent
  ]
})
export class SharedModule {}
