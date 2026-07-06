<p>Hi <strong>{{ model.employee_first_name }}</strong>,</p>

<p>Your <strong>{{ model.leave_type }}</strong> request from <strong>{{ model.from_date }}</strong> to <strong>{{ model.to_date }}</strong> has been <strong>{{ model.status }}</strong>.</p>

<table style="background:#f9fafb;border-radius:8px;padding:16px 24px;width:100%;margin:16px 0;border-collapse:collapse;">
  <tr>
    <td style="padding:8px 12px;color:#6b7280;width:160px;white-space:nowrap;">Leave Type</td>
    <td style="padding:8px 12px;">{{ model.leave_type }}</td>
  </tr>
  <tr style="background:#fff;">
    <td style="padding:8px 12px;color:#6b7280;">From</td>
    <td style="padding:8px 12px;">{{ model.from_date }}</td>
  </tr>
  <tr>
    <td style="padding:8px 12px;color:#6b7280;">To</td>
    <td style="padding:8px 12px;">{{ model.to_date }}</td>
  </tr>
  <tr style="background:#fff;">
    <td style="padding:8px 12px;color:#6b7280;">Status</td>
    <td style="padding:8px 12px;"><strong>{{ model.status }}</strong></td>
  </tr>
  <tr>
    <td style="padding:8px 12px;color:#6b7280;">Approver Remarks</td>
    <td style="padding:8px 12px;">{{ model.remarks }}</td>
  </tr>
</table>

<p>
  <a href="{{ model.review_url }}" style="background:#4f46e5;color:#fff;padding:10px 20px;border-radius:6px;text-decoration:none;display:inline-block;">View Request</a>
</p>

<p style="color:#9ca3af;font-size:13px;">
  This is an automated notification from Ariel HR.
</p>
