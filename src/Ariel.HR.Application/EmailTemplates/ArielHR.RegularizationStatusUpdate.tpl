<p>Hi <strong>{{ model.employee_first_name }}</strong>,</p>

<p>Your attendance regularization request for <strong>{{ model.attendance_date }}</strong> has been <strong>{{ model.status }}</strong>.</p>

<table style="background:#f9fafb;border-radius:8px;padding:16px 24px;width:100%;margin:16px 0;border-collapse:collapse;">
  <tr>
    <td style="padding:8px 12px;color:#6b7280;width:160px;white-space:nowrap;">Attendance Date</td>
    <td style="padding:8px 12px;"><strong>{{ model.attendance_date }}</strong></td>
  </tr>
  <tr style="background:#fff;">
    <td style="padding:8px 12px;color:#6b7280;">Status</td>
    <td style="padding:8px 12px;"><strong>{{ model.status }}</strong></td>
  </tr>
  <tr>
    <td style="padding:8px 12px;color:#6b7280;">Reviewer Remarks</td>
    <td style="padding:8px 12px;">{{ model.remarks }}</td>
  </tr>
</table>

<p>
  <a href="{{ model.review_url }}" style="background:#4f46e5;color:#fff;padding:10px 20px;border-radius:6px;text-decoration:none;display:inline-block;">View Request</a>
</p>

<p style="color:#9ca3af;font-size:13px;">
  This is an automated notification from Ariel HR.
</p>
