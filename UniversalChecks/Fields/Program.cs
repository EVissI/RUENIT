using System;
using System.Windows;
using W=System.Windows.Controls;
using F=System.Windows.Forms;

internal static class Fields {
 [STAThread] static void Main(string[] args){
  if(args.Length!=2||!Guid.TryParseExact(args[1],"N",out _))return;
  string title="RUENIT QA "+args[1];
  if(args[0]=="forms"){
   F.Application.EnableVisualStyles();
   using var form=new F.Form{Text=title,Width=530,Height=510};
   int y=12;
   void Add(F.Control field,string name,int height=32){
    field.AccessibleName=field.Name=name;
    field.SetBounds(18,y,455,height);
    form.Controls.Add(field);y+=height+14;
   }
   Add(new F.TextBox(),"plain");
   Add(new F.TextBox{Multiline=true},"multi",70);
   Add(new F.RichTextBox(),"rich",85);
   Add(new F.TextBox{UseSystemPasswordChar=true},"password");
   Add(new F.TextBox{PasswordChar='*'},"customPassword");
   Add(new F.TextBox{ReadOnly=true,Text="Fixed"},"locked");
   Add(new F.Button{Text="Done"},"button");
   form.Shown+=(s,e)=>form.Controls[0].Focus();
   F.Application.Run(form);
  }else if(args[0]=="wpf"){
   var ui=new Application();
   var stack=new W.StackPanel{Margin=new Thickness(16)};
   void Add(FrameworkElement field,string name,int height=32){
    field.Height=height;field.Margin=new Thickness(0,0,0,12);
    System.Windows.Automation.AutomationProperties.SetAutomationId(field,name);
    System.Windows.Automation.AutomationProperties.SetName(field,name);
    stack.Children.Add(field);
   }
   Add(new W.TextBox(),"plain");
   Add(new W.TextBox{AcceptsReturn=true},"multi",70);
   Add(new W.RichTextBox(),"rich",85);
   Add(new W.PasswordBox(),"password");
   Add(new W.TextBox{IsReadOnly=true,Text="Fixed"},"locked");
   Add(new W.Button{Content="Done"},"button");
   var win=new Window{Title=title,Width=530,Height=490,Content=stack};
   win.Loaded+=(s,e)=>stack.Children[0].Focus();
   ui.Run(win);
  }
 }
}
