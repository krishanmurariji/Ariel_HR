<p>Hi <strong>{{ model.assignee_first_name }}</strong>,</p>

<p>A helpdesk ticket has been assigned to you.</p>

<table style="background:#f9fafb;border-radius:8px;padding:16px 24px;width:100%;margin:16px 0;border-collapse:collapse;">
  <tr>
    <td style="padding:8px 12px;color:#6b7280;width:160px;white-space:nowrap;">Ticket Number</td>
    <td style="padding:8px 12px;"><strong>{{ model.ticket_number }}</strong></td>
  </tr>
  <tr style="background:#fff;">
    <td style="padding:8px 12px;color:#6b7280;">Subject</td>
    <td style="padding:8px 12px;">{{ model.subject }}</td>
  </tr>
  <tr>
    <td style="padding:8px 12px;color:#6b7280;">Raised By</td>
    <td style="padding:8px 12px;">{{ model.raised_by_name }}</td>
  </tr>
</table>

<p>
  <a href="{{ model.view_url }}" style="background:#4f46e5;color:#fff;padding:10px 20px;border-radius:6px;text-decoration:none;display:inline-block;">View Ticket</a>
</p>

<p style="color:#9ca3af;font-size:13px;">
  This is an automated notification from Ariel HR.
</p>
