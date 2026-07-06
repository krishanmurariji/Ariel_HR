<p>Hi <strong>{{ model.manager_first_name }}</strong>,</p>

<p><strong>{{ model.employee_name }}</strong> has submitted an attendance regularization request that needs your review.</p>

<table style="background:#f9fafb;border-radius:8px;padding:16px 24px;width:100%;margin:16px 0;border-collapse:collapse;">
  <tr>
    <td style="padding:8px 12px;color:#6b7280;width:160px;white-space:nowrap;">Employee</td>
    <td style="padding:8px 12px;"><strong>{{ model.employee_name }}</strong></td>
  </tr>
  <tr style="background:#fff;">
    <td style="padding:8px 12px;color:#6b7280;">Attendance Date</td>
    <td style="padding:8px 12px;"><strong>{{ model.attendance_date }}</strong></td>
  </tr>
  <tr>
    <td style="padding:8px 12px;color:#6b7280;">Requested Check-In</td>
    <td style="padding:8px 12px;">{{ model.requested_check_in }}</td>
  </tr>
  <tr style="background:#fff;">
    <td style="padding:8px 12px;color:#6b7280;">Requested Check-Out</td>
    <td style="padding:8px 12px;">{{ model.requested_check_out }}</td>
  </tr>
  <tr>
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
