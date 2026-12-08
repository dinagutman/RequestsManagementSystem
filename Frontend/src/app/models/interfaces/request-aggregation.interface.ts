export interface RequestAggregation {
  totalCount: number;
  statusCounts: { [key: number]: number };
  priorityCounts: { [key: number]: number };
  /** Open (not completed) requests nobody is handling. */
  unassignedOpenCount: number;
  generatedAt: string;
}
