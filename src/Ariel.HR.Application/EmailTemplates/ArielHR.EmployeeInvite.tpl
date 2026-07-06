<p>Hi <strong>{{ model.first_name }} {{ model.last_name }}</strong>,</p>

<p>Your Ariel HR account has been created. You can now log in using the credentials below.</p>

<table style="background:#f9fafb;border-radius:8px;padding:16px 24px;width:100%;margin:16px 0;border-collapse:collapse;">
  <tr>
    <td style="padding:8px 12px;color:#6b7280;width:160px;white-space:nowrap;">Login URL</td>
    <td style="padding:8px 12px;">
      <a href="{{ model.login_url }}" style="color:#4f46e5;text-decoration:none;">{{ model.login_url }}</a>
    </td>
  </tr>
  <tr style="background:#fff;">
    <td style="padding:8px 12px;color:#6b7280;">Username / Email</td>
    <td style="padding:8px 12px;"><strong>{{ model.email }}</strong></td>
  </tr>
  <tr>
    <td style="padding:8px 12px;color:#6b7280;">Temporary Password</td>
    <td style="padding:8px 12px;"><strong>{{ model.password }}</strong></td>
  </tr>
</table>

<p style="color:#ef4444;"><strong>Please change your password immediately after your first login.</strong></p>

<p style="color:#9ca3af;font-size:13px;">
  If you have any questions, contact your HR administrator.
</p>
