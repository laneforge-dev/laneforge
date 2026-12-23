export interface LineLimit {
  visible: number;
  hidden: number;
  canExpand: boolean;
  tooLarge: boolean;
  expand: () => void;
}
