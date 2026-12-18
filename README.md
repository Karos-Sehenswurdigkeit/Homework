## Coding specification ##

### Coding block ###

+ Put extra new line before and after a **class** unless it's the first line or the last line of the code  
For example:  
```csharp
public class NoMeaning1
{
    public string Name { get ; set ; }
}

public class ReallyNoMeaning2
{
    public string Tail { get ; set ; }
}
```
+ Put extra new line between field and method, or property and method, but do not need to put new line between field and property  
For example:
```csharp
public class Demo
{
    public int OneInteger ;
    public string OneString { get ; set ; }     // No new line before the property

    public void Main ()                         // Add new line before like this
}
```
Therefore, it's recommended to write all needed field, property or method at once
+ No need to put extra line before the first thing or after the last thing you write inside a class. You can refer to previous code esamples  


### Naming convention   ###

+ For private field, use _lowerCamelCase, for example:  
```csharp
private int _monthSalary
```

+ For interface, use IUpperCamelCase, for example:  
```csharp
public interface IUpdateStatus
{
    //...
}
```
+ For local variable and parameter, use lowerCamelCase, for example:  
```csharp
public string GetPosts(string postIdentity)
{
    int numberOfPost = 0 ;
}
```
+ All others that are not mentioned are in UpperCamelCase, for example, a public field, a method, etc.:  
```csharp
public class GetOutput
{
    public string ReturnSomething
    {
        return "This is an example" ;
    }
}
```


### Indentation ###

+ Use 4-space indentation, regardless of 4 spaces or one indent. 
