using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AgriSense.Services;
namespace AgriSense.Areas.Accounts.Controllers;
[Area("Accounts")]
public class AccountController(OtpService otp,SignInManager<IdentityUser> sign,UserManager<IdentityUser> users):Controller
{
    [AllowAnonymous,HttpGet("/login"),HttpGet("/register"),HttpGet("/otp/reset")]
    public IActionResult Legacy()=>Redirect("/account/"+(Request.Path.Value switch {
        "/register"=>"register","/otp/reset"=>"forgot-password",_=>"login"})+Request.QueryString);

    string Safe(string? url)=>Url.IsLocalUrl(url)?url!:"/dashboard";
    [AllowAnonymous,HttpGet("/account/{step}")]
    public IActionResult Page(string step,string? returnUrl)
    {
        if(step is not ("login" or "register" or "confirm-email" or "forgot-password" or "reset-password"))return NotFound();
        if(User.Identity?.IsAuthenticated==true)return LocalRedirect(Safe(returnUrl));
        ViewBag.ReturnUrl=Safe(returnUrl);
        if(step is "confirm-email" or "reset-password"){
            ViewBag.Email=TempData.Peek(step);
            if(ViewBag.Email==null)return Redirect(step=="confirm-email"?"/account/register":"/account/forgot-password");
            ViewBag.Until=TempData.Peek(step+"Until");
        }
        return View("Code",step);
    }

    [AllowAnonymous,HttpPost("/account/{step}"),HttpPost("/account/reset-password/new",Order=-1)]
    public async Task<IActionResult> Submit([FromRoute]string? step,[FromForm]string? email,[FromForm]string? password,[FromForm]string? confirmPassword,[FromForm]string? code,[FromForm]string? returnUrl,[FromForm]string? token)
    {
        if(step==null)step="new";
        else if(step=="new")return NotFound();
        if(User.Identity?.IsAuthenticated==true)return LocalRedirect(Safe(returnUrl));
        email=email?.Trim();
        ViewBag.ReturnUrl=Safe(returnUrl);
        ViewBag.Token=token;
        bool registration=step is "register" or "confirm-email" or "resend-confirmation";
        var target=registration?"confirm-email":"reset-password";
        if(step is "confirm-email" or "reset-password" or "resend-confirmation" or "resend-reset")
            email=TempData.Peek(target) as string;
        ViewBag.Email=email;
        ViewBag.Until=TempData.Peek(target+"Until");
        IActionResult Error(string ar,string en){
            ViewBag.Error=Request.Cookies["language"]=="en"?en:ar;
            return View("Code",step?.StartsWith("resend-")==true?target:step);
        }
        if(step is not ("login" or "register" or "forgot-password" or "confirm-email" or "reset-password" or "resend-confirmation" or "resend-reset" or "new"))return NotFound();
        if(email==null||email.Length>200||!InputValidation.Email(email))
            return Error("راجع البريد الإلكتروني أو ابدأ من جديد.","Check your email address or start again.");
        var user=await users.FindByEmailAsync(email);
        if(step=="login"){
            if(user!=null && password is {Length:>0 and <=128}){
                var result=await sign.PasswordSignInAsync(user,password,false,true);
                if(result.Succeeded)return LocalRedirect(Safe(returnUrl));
                if(result.IsLockedOut)return Error("حاول بعد 15 دقيقة.","Try again in 15 minutes.");
            }
            return Error("راجع البريد وكلمة المرور.","Check your email and password.");
        }
        if(step is "register" or "forgot-password" or "resend-confirmation" or "resend-reset"){
            if(registration && user?.EmailConfirmed==true)return Error("البريد مسجل بالفعل. سجّل الدخول.","Already registered. Sign in.");
            if(!registration && user==null)return Error("البريد غير مسجل.","Email not registered.");
            if(!registration && !user!.EmailConfirmed)return Error("أكمل تأكيد البريد أولًا.","Confirm your email first.");
            if(!await otp.Send(email,registration?"register":"reset"))
                return Error("تعذّر إرسال رمز جديد. استخدم آخر رمز أو حاول لاحقًا.","Could not send a new code. Use the last code or retry later.");
            TempData[target]=email;
            TempData[target+"Until"]=DateTimeOffset.UtcNow.AddMinutes(1).ToUnixTimeMilliseconds().ToString();
            return Redirect("/account/"+target+QueryString.Create("returnUrl",Safe(returnUrl)));
        }
        if(step is "confirm-email" or "new"){
            if(password!=confirmPassword)return Error("كلمتا المرور غير متطابقتين.","Passwords do not match.");
            if(InputValidation.PasswordError(password,email,user?.UserName) is string reason)
                return Error(reason,"Check password requirements and avoid your email or username.");
        }
        if(step=="new"){
            if(user==null||token==null||!(await users.ResetPasswordAsync(user,token,password!)).Succeeded)
                return Error("اطلب رمزًا جديدًا لاستعادة كلمة المرور.","Request a new reset code.");
            TempData["changed"]="yes";
            return Redirect("/account/login");
        }
        if(user==null||code==null||!await otp.Finish(email,registration?"register":"reset",code,password))
            return Error("الرمز غير صحيح أو انتهت صلاحيته.","Invalid or expired code.");
        TempData.Remove(target);
        if(registration){
            await sign.SignInAsync(user,false);
            return LocalRedirect(Safe(returnUrl));
        }
        ViewBag.Token=await users.GeneratePasswordResetTokenAsync(user);
        return View("Code","new");
    }

    [HttpPost("/account/logout")]
    public async Task<IActionResult> Logout(){await sign.SignOutAsync();return Redirect("/account/login");}
}
