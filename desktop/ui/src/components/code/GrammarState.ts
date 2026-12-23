import type { languages } from "monaco-editor/editor/editor.api";
import type { StateStack } from "shiki/textmate";

export class GrammarState implements languages.IState {
  constructor(readonly stack: StateStack) {}

  clone(): GrammarState {
    return new GrammarState(this.stack);
  }

  equals(other: languages.IState): boolean {
    return other instanceof GrammarState && other.stack.equals(this.stack);
  }
}
