export interface HealthDto {
  status: 'healthy' | 'unhealthy';
  database: boolean;
}
