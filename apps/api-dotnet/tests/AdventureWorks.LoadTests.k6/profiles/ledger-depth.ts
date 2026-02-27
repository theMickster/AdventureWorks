import { sleep } from 'k6';
import exec from 'k6/execution';
import { createHandleSummary, loadTestConfig } from '../config.ts';
import { authenticatedGet } from '../helpers/http.ts';

// Confirmed against AdventureWorks_Load: live IDs start at 100000 and archive IDs end at 89253, so
// this cursor lands in the archive. Purchase orders in April 2011 are only IDs 1 to 15, less than one
// page, so the filtered first page has to scan both tables back to the first record.
const ARCHIVE_CURSOR = 'cursor=45000';
const OLDEST_PURCHASES = 'type=P&startDate=2011-04-01&endDate=2011-04-30';

const CASE_QUERIES: Record<string, string> = {
  first_page: '',
  archive_page: ARCHIVE_CURSOR,
  first_page_filtered: OLDEST_PURCHASES,
  archive_page_filtered: `${OLDEST_PURCHASES}&${ARCHIVE_CURSOR}`,
};

const CASE_SECONDS = 60;
const GRACEFUL_STOP_SECONDS = 10;

// The cases run one after another so that a slow scan cannot inflate another case's numbers.
const scenarios = Object.fromEntries(
  Object.keys(CASE_QUERIES).map((name, index) => [
    name,
    {
      executor: 'constant-vus',
      vus: 10,
      duration: `${CASE_SECONDS}s`,
      gracefulStop: `${GRACEFUL_STOP_SECONDS}s`,
      startTime: `${index * (CASE_SECONDS + GRACEFUL_STOP_SECONDS)}s`,
    },
  ]),
);

export const options = {
  scenarios,
  insecureSkipTLSVerify: loadTestConfig.insecureSkipTLSVerify,
  thresholds: {
    http_req_failed: ['rate==0'],
    ...Object.fromEntries(Object.keys(CASE_QUERIES).map((name) => [`http_req_duration{scenario:${name}}`, ['p(95)<500']])),
  },
};

export const handleSummary = createHandleSummary('ledger-depth');

function readPage(query: string) {
  return authenticatedGet(`/api/v1/inventory/transactions?${query}`);
}

// An empty or wrong database would answer quickly and produce good-looking numbers.
export function setup() {
  for (const [name, query] of Object.entries(CASE_QUERIES)) {
    const response = readPage(query);
    const items = response.status === 200 ? (response.json('items') as unknown[]) : [];

    if (items.length === 0) {
      throw new Error(`Case '${name}' returned status ${response.status} and no transactions.`);
    }
  }
}

export default function () {
  readPage(CASE_QUERIES[exec.scenario.name]);
  sleep(0.5);
}
