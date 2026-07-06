<p>Hi <strong>{{ model.manager_first_name }}</strong>,</p>

<p><strong>{{ model.employee_name }}</strong> has applied for leave that needs your review.</p>

<table style="background:#f9fafb;border-radius:8px;padding:16px 24px;width:100%;margin:16px 0;border-collapse:collapse;">
  <tr>
    <td style="padding:8px 12px;color:#6b7280;width:160px;white-space:nowrap;">Employee</td>
    <td style="padding:8px 12px;"><strong>{{ model.employee_name }}</strong></td>
  </tr>
  <tr style="background:#fff;">
    <td style="padding:8px 12px;color:#6b7280;">Leave Type</td>
    <td style="padding:8px 12px;">{{ model.leave_type }}</td>
  </tr>
  <tr>
    <td style="padding:8px 12px;color:#6b7280;">From</td>
    <td style="padding:8px 12px;">{{ model.from_date }}</td>
  </tr>
  <tr style="background:#fff;">
    <td style="padding:8px 12px;color:#6b7280;">To</td>
    <td style="padding:8px 12px;">{{ model.to_date }}</td>
  </tr>
  <tr>
    <td style="padding:8px 12px;color:#6b7280;">Number of Days</td>
    <td style="padding:8px 12px;">{{ model.number_of_days }}</td>
  </tr>
  <tr style="background:#fff;">
    <td style="padding:8px 12px;color:#6b7280;">Reason</td>
    <td style="padding:8px 12px;">{{ model.reason }}</td>
  </tr>
</table>

<p>
  <a href="{{ model.review_url }}" style="background:#4f46e5;color:#fff;padding:10px 20px;border-radius:6px;text-decoration:none;display:inline-block;">Review Request</a>
</p>

<p style="color:#9ca3af;font-size:13px;">
  This is an automated notification from Ariel HR.
</p>
