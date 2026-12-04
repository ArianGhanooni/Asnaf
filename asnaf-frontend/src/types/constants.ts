import type { QTreeNode } from 'quasar';

export interface ConstantDTO {
  id: string; // GUID
  parentId: string | null;
  title: string;
  desc?: string | null | undefined;
  constantValue?: string | null | undefined;
  jsonData?: string | null | undefined;
  priority?: number | null | undefined;
  color?: string | null | undefined;
  icon?: string | null | undefined;
  disabled?: boolean | undefined;
  hidden?: boolean | undefined;
  createAt?: string | undefined;
  lastModifiedAt?: string | undefined;
  constants?: ConstantDTO[] | undefined;
  children?: ConstantTreeNode[] | undefined;
}

export type ConstantTreeNode = QTreeNode<{
  id: string;
  data: ConstantDTO;
}>;

export interface ConstantFormPayload {
  id?: string | undefined;
  parentId?: string | null | undefined;
  title: string;
  constantValue?: string | null | undefined;
  desc?: string | null | undefined;
  priority?: number | null | undefined;
  color?: string | null | undefined;
  icon?: string | null | undefined;
  disabled: boolean;
}
