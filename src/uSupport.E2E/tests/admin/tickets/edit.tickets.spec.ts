import { Page, expect } from '@playwright/test';
import { test } from '@umbraco-cms/acceptance-test-helpers';
import { TICKETS, TICKETS_OVERVIEW, createTicket } from '../../helpers';

const UNKNOWN_TYPE_ID = '11111111-1111-1111-1111-111111111111';
const UNKNOWN_STATUS_ID = '22222222-2222-2222-2222-222222222222';

test('Ticket with an unknown type stays listed', async ({ page }) => {
  const ticket = `Unknown type ${Date.now()}`;
  const row = page.locator('usupport-tickets-table[list="active"]').getByRole('cell', { name: ticket });
  const type = page.getByTestId('workspace:usupport-ticket').getByLabel('Type');
  const save = page.getByRole('button', { name: 'Save', exact: true });

  await createTicket(page, TICKETS.generalQuestion.type, ticket);
  await row.click();
  await expect(type).toBeVisible(); // Save does nothing until the ticket has loaded

  // The editor only offers known types, so swap the type in the request it sends
  await page.route('**/usupport/ticket/*', (route) =>
    route.request().method() === 'PUT'
      ? route.continue({ postData: JSON.stringify({ ...route.request().postDataJSON(), typeId: UNKNOWN_TYPE_ID }) })
      : route.fallback(),
  );
  const response = page.waitForResponse((r) => r.request().method() === 'PUT');
  await save.click();
  expect((await response).request().postDataJSON().typeId).toBe(UNKNOWN_TYPE_ID);
  await page.unrouteAll();

  await page.goto(TICKETS_OVERVIEW);
  await row.click();

  // and it can be given a known type again
  await type.selectOption(TICKETS.systemError.type);
  await save.click();
  await expect(page.locator('uui-toast-notification').getByText('Ticket saved')).toBeVisible();
});

test('Ticket cannot get an unknown status', async ({ page }) => {
  const ticket = `Unknown status ${Date.now()}`;

  await createTicket(page, TICKETS.generalQuestion.type, ticket);
  await openTicket(page, ticket);

  await page.route('**/usupport/ticket/*', (route) =>
    route.request().method() === 'PUT'
      ? route.continue({ postData: JSON.stringify({ ...route.request().postDataJSON(), statusId: UNKNOWN_STATUS_ID }) })
      : route.fallback(),
  );
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.locator('uui-toast-notification').getByText("The ticket status doesn't exist")).toBeVisible();
});

test('Save and send email tells whether the email was sent', async ({ page }) => {
  const ticket = `Email ${Date.now()}`;
  const toast = page.locator('uui-toast-notification');
  const sendEmail = page.getByRole('button', { name: 'Save and send email' });
  const emailRows = page.locator('umb-history-item').getByText('Email sent to');

  await createTicket(page, TICKETS.generalQuestion.type, ticket);

  const template = await setUpdateTemplate(page, '/Views/Missing.cshtml');
  try {
    await openTicket(page, ticket);
    await sendEmail.click();
    await expect(toast.getByText("the email couldn't be sent")).toBeVisible();
    await page.getByRole('tab', { name: 'History' }).click();
    await expect(page.locator('umb-history-item').first()).toBeVisible();
    await expect(emailRows).toHaveCount(0);
  } finally {
    await setUpdateTemplate(page, template);
  }

  await openTicket(page, ticket);
  await sendEmail.click();
  await expect(toast.getByText('email sent to the author')).toBeVisible();
  await page.getByRole('tab', { name: 'History' }).click();
  await expect(emailRows).toHaveCount(1);
});

async function openTicket(page: Page, title: string) {
  await page.goto(TICKETS_OVERVIEW);
  await page.locator('usupport-tickets-table[list="active"]').getByRole('cell', { name: title }).click();
  // Save does nothing until the ticket has loaded
  await expect(page.getByTestId('workspace:usupport-ticket').getByLabel('Type')).toBeVisible();
}

/** Points the updated ticket email at another view and returns the path it had. */
async function setUpdateTemplate(page: Page, path: string) {
  await page.goto('/umbraco/section/usupport/workspace/usupport-settings');
  const input = page.getByRole('textbox', { name: 'Template: updated ticket' });
  const previous = await input.inputValue();
  await input.fill(path);
  const saved = page.waitForResponse((r) => r.request().method() === 'PUT' && r.ok());
  await page.getByRole('button', { name: 'Save' }).click();
  await saved;
  return previous;
}
